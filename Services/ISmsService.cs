using Dapper;
using KTSWeb.Data;
using KTSWeb.Exceptions;
using KTSWeb.Models.Entities;
using KTSWeb.Services;
using Microsoft.Data.Sqlite;
using System.Text;
using System.Text.Json;

namespace KTSWeb.Services
{
	public interface ISmsService
	{
		// SMS Gönderme
		Task<bool> SendTemplateSmsAsync(string telefon, int sablonId, Dictionary<string, string>? degiskenler = null, string? aliciAdi = null);

		// SMS Ayarları
		Task<SmsAyarlari?> GetVarsayilanSmsAyarlariAsync();
		Task<IEnumerable<SmsAyarlari>> GetSmsAyarlariAsync();
		Task<int> CreateSmsAyarlariAsync(SmsAyarlari ayarlar);
		Task<bool> UpdateSmsAyarlariAsync(SmsAyarlari ayarlar);
		Task<bool> DeleteSmsAyarlariAsync(int id);
		Task<bool> TestSmsConnectionAsync(SmsAyarlari ayarlar);

		// SMS Şablonları
		Task<IEnumerable<SmsSablonu>> GetSmsSablonlariAsync();
		Task<SmsSablonu?> GetSmsSablonuAsync(int id);
		Task<int> CreateSmsSablonuAsync(SmsSablonu sablon);
		Task<bool> UpdateSmsSablonuAsync(SmsSablonu sablon);
		Task<bool> DeleteSmsSablonuAsync(int id);

		// SMS Geçmişi
		Task<IEnumerable<SmsGecmisi>> GetSmsGecmisiAsync(DateTime? baslangic = null, DateTime? bitis = null, int? cariId = null);
		Task<SmsGecmisi?> GetSmsDetayAsync(int id);

		// Kredi Bakiye Sorgulama
		Task<decimal> GetSmsKrediAsync();
	}

	public class SmsService : ISmsService
	{
		private readonly string _connectionString;
		private readonly IRepository<SmsAyarlari> _smsAyarlariRepository;
		private readonly IRepository<SmsSablonu> _smsSablonuRepository;
		private readonly IRepository<SmsGecmisi> _smsGecmisiRepository;
		private readonly ILogger<SmsService> _logger;
		private readonly HttpClient _httpClient;

		public SmsService(
			string connectionString,
			IRepository<SmsAyarlari> smsAyarlariRepository,
			IRepository<SmsSablonu> smsSablonuRepository,
			IRepository<SmsGecmisi> smsGecmisiRepository,
			ILogger<SmsService> logger,
			HttpClient httpClient)
		{
			_connectionString = connectionString;
			_smsAyarlariRepository = smsAyarlariRepository;
			_smsSablonuRepository = smsSablonuRepository;
			_smsGecmisiRepository = smsGecmisiRepository;
			_logger = logger;
			_httpClient = httpClient;
		}

		#region SMS Gönderme

		public async Task<bool> SendSmsAsync(string telefon, string mesaj, string? aliciAdi = null)
		{
			var smsAyarlari = await GetVarsayilanSmsAyarlariAsync();
			if (smsAyarlari == null)
			{
				throw new BusinessLogicException("Varsayılan SMS ayarları bulunamadı");
			}

			// Telefon numarasını temizle
			telefon = CleanPhoneNumber(telefon);
			if (!IsValidPhoneNumber(telefon))
			{
				throw new BusinessLogicException("Geçersiz telefon numarası");
			}

			var gecmis = new SmsGecmisi
			{
				TelefonNo = telefon,
				AliciAdi = aliciAdi ?? telefon,
				Mesaj = mesaj,
				Durum = "Beklemede",
				GonderenKullaniciId = 1 // Session'dan alınacak
			};

			var gecmisId = await _smsGecmisiRepository.InsertAsync(gecmis);

			try
			{
				await SendSmsInternalAsync(smsAyarlari, telefon, mesaj);

				// Başarılı olarak güncelle
				gecmis.Id = gecmisId;
				gecmis.Durum = "Gönderildi";
				gecmis.GonderimTarihi = DateTime.Now;
				await _smsGecmisiRepository.UpdateAsync(gecmis);

				_logger.LogInformation("SMS başarıyla gönderildi: {Telefon}", telefon);
				return true;
			}
			catch (Exception ex)
			{
				// Hata olarak güncelle
				gecmis.Id = gecmisId;
				gecmis.Durum = "Hata";
				gecmis.HataMesaji = ex.Message;
				await _smsGecmisiRepository.UpdateAsync(gecmis);

				_logger.LogError(ex, "SMS gönderimi başarısız: {Telefon}", telefon);
				throw new BusinessLogicException($"SMS gönderilemedi: {ex.Message}");
			}
		}

		public async Task<bool> SendBulkSmsAsync(List<SmsAlici> alicilar, string mesaj, int? kampanyaId = null)
		{
			var smsAyarlari = await GetVarsayilanSmsAyarlariAsync();
			if (smsAyarlari == null)
			{
				throw new BusinessLogicException("Varsayılan SMS ayarları bulunamadı");
			}

			var basariliSayisi = 0;
			var hataliSayisi = 0;

			foreach (var alici in alicilar)
			{
				try
				{
					var temizTelefon = CleanPhoneNumber(alici.Telefon);
					if (!IsValidPhoneNumber(temizTelefon))
					{
						hataliSayisi++;
						continue;
					}

					var gecmis = new SmsGecmisi
					{
						TelefonNo = temizTelefon,
						AliciAdi = alici.Ad,
						Mesaj = mesaj,
						Durum = "Beklemede",
						CariId = alici.CariId,
						KampanyaId = kampanyaId,
						SmsTuru = "Kampanya",
						GonderenKullaniciId = 1
					};

					var gecmisId = await _smsGecmisiRepository.InsertAsync(gecmis);

					await SendSmsInternalAsync(smsAyarlari, temizTelefon, mesaj);

					gecmis.Id = gecmisId;
					gecmis.Durum = "Gönderildi";
					gecmis.GonderimTarihi = DateTime.Now;
					await _smsGecmisiRepository.UpdateAsync(gecmis);

					basariliSayisi++;

					// Rate limiting - saniyede 3 SMS
					await Task.Delay(333);
				}
				catch (Exception ex)
				{
					hataliSayisi++;
					_logger.LogError(ex, "Toplu SMS hatası: {Telefon}", alici.Telefon);
				}
			}

			_logger.LogInformation("Toplu SMS tamamlandı. Başarılı: {Basarili}, Hatalı: {Hatali}",
				basariliSayisi, hataliSayisi);

			return basariliSayisi > 0;
		}

		public async Task<bool> SendTemplateSmsAsync(string telefon, int sablonId, Dictionary<string, string>? degiskenler = null, string? aliciAdi = null)
		{
			var sablon = await _smsSablonuRepository.GetByIdAsync(sablonId);
			if (sablon == null)
			{
				throw new KeyNotFoundException("SMS şablonu bulunamadı");
			}

			var mesaj = sablon.Icerik;

			// Değişkenleri değiştir
			if (degiskenler != null)
			{
				foreach (var degisken in degiskenler)
				{
					mesaj = mesaj.Replace($"{{{degisken.Key}}}", degisken.Value);
				}
			}

			return await SendSmsAsync(telefon, mesaj, aliciAdi);
		}

		private async Task SendSmsInternalAsync(SmsAyarlari ayarlar, string telefon, string mesaj)
		{
			switch (ayarlar.SaglaciAdi.ToLower())
			{
				case "netgsm":
					await SendNetGsmAsync(ayarlar, telefon, mesaj);
					break;
				case "iletimerkezi":
					await SendIletimMerkeziAsync(ayarlar, telefon, mesaj);
					break;
				case "twilio":
					await SendTwilioAsync(ayarlar, telefon, mesaj);
					break;
				default:
					throw new BusinessLogicException($"Desteklenmeyen SMS sağlayıcısı: {ayarlar.SaglaciAdi}");
			}
		}

		#endregion

		#region SMS Sağlayıcı Entegrasyonları

		private async Task SendNetGsmAsync(SmsAyarlari ayarlar, string telefon, string mesaj)
		{
			var url = "https://api.netgsm.com.tr/sms/send/get";

			var parameters = new Dictionary<string, string>
			{
				["usercode"] = ayarlar.KullaniciAdi,
				["password"] = DecryptPassword(ayarlar.Sifre),
				["gsmno"] = telefon,
				["message"] = mesaj,
				["msgheader"] = ayarlar.Baslik ?? "BILGILENDIRME"
			};

			var response = await SendHttpRequestAsync(url, parameters);

			if (!response.StartsWith("00"))
			{
				throw new BusinessLogicException($"NetGSM hatası: {GetNetGsmErrorMessage(response)}");
			}
		}

		private async Task SendIletimMerkeziAsync(SmsAyarlari ayarlar, string telefon, string mesaj)
		{
			var url = "https://api.iletimerkezi.com/v1/send-sms";

			var request = new
			{
				request = new
				{
					authentication = new
					{
						username = ayarlar.KullaniciAdi,
						password = DecryptPassword(ayarlar.Sifre)
					},
					order = new
					{
						sender = ayarlar.Baslik ?? "BILGILENDIRME",
						sendDateTime = "",
						iys = 1,
						iysList = "BIREYSEL",
						message = new
						{
							text = mesaj,
							receipents = new[]
							{
								new { gsm = telefon }
							}
						}
					}
				}
			};

			var json = JsonSerializer.Serialize(request);
			var content = new StringContent(json, Encoding.UTF8, "application/json");

			var response = await _httpClient.PostAsync(url, content);
			var responseText = await response.Content.ReadAsStringAsync();

			if (!response.IsSuccessStatusCode)
			{
				throw new BusinessLogicException($"İletim Merkezi hatası: {responseText}");
			}
		}

		private async Task SendTwilioAsync(SmsAyarlari ayarlar, string telefon, string mesaj)
		{
			// Twilio entegrasyonu için Twilio NuGet paketi gerekli
			// Bu örnekte HTTP API kullanılıyor

			var accountSid = ayarlar.KullaniciAdi;
			var authToken = DecryptPassword(ayarlar.Sifre);
			var fromNumber = ayarlar.Baslik; // Twilio phone number

			var url = $"https://api.twilio.com/2010-04-01/Accounts/{accountSid}/Messages.json";

			var parameters = new Dictionary<string, string>
			{
				["From"] = fromNumber,
				["To"] = telefon,
				["Body"] = mesaj
			};

			var credentials = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{accountSid}:{authToken}"));
			_httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", credentials);

			var content = new FormUrlEncodedContent(parameters);
			var response = await _httpClient.PostAsync(url, content);

			if (!response.IsSuccessStatusCode)
			{
				var error = await response.Content.ReadAsStringAsync();
				throw new BusinessLogicException($"Twilio hatası: {error}");
			}
		}

		#endregion

		#region SMS Ayarları

		public async Task<SmsAyarlari?> GetVarsayilanSmsAyarlariAsync()
		{
			using var connection = new SqliteConnection(_connectionString);
			return await connection.QueryFirstOrDefaultAsync<SmsAyarlari>(
				"SELECT * FROM SmsAyarlari WHERE VarsayilanMi = 1 AND Aktif = 1");
		}

		public async Task<IEnumerable<SmsAyarlari>> GetSmsAyarlariAsync()
		{
			using var connection = new SqliteConnection(_connectionString);
			return await connection.QueryAsync<SmsAyarlari>(
				"SELECT * FROM SmsAyarlari WHERE Aktif = 1 ORDER BY VarsayilanMi DESC, SaglaciAdi");
		}

		public async Task<int> CreateSmsAyarlariAsync(SmsAyarlari ayarlar)
		{
			ayarlar.Sifre = EncryptPassword(ayarlar.Sifre);

			if (ayarlar.VarsayilanMi)
			{
				await SetAllDefaultToFalseAsync();
			}

			return await _smsAyarlariRepository.InsertAsync(ayarlar);
		}

		public async Task<bool> UpdateSmsAyarlariAsync(SmsAyarlari ayarlar)
		{
			if (!string.IsNullOrEmpty(ayarlar.Sifre) && !ayarlar.Sifre.StartsWith("ENCRYPTED:"))
			{
				ayarlar.Sifre = EncryptPassword(ayarlar.Sifre);
			}

			if (ayarlar.VarsayilanMi)
			{
				await SetAllDefaultToFalseAsync();
			}

			ayarlar.GuncellemeTarihi = DateTime.Now;
			return await _smsAyarlariRepository.UpdateAsync(ayarlar);
		}

		public async Task<bool> DeleteSmsAyarlariAsync(int id)
		{
			return await _smsAyarlariRepository.DeleteAsync(id);
		}

		public async Task<bool> TestSmsConnectionAsync(SmsAyarlari ayarlar)
		{
			try
			{
				// Test SMS'i kendisine gönder (eğer telefon numarası varsa)
				if (!string.IsNullOrEmpty(ayarlar.ApiAnahtari)) // Test telefonu olarak kullan
				{
					await SendSmsInternalAsync(ayarlar, ayarlar.ApiAnahtari, "KTS Web SMS test mesajı");
					return true;
				}

				return false;
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "SMS bağlantı testi başarısız: {Saglayici}", ayarlar.SaglaciAdi);
				return false;
			}
		}

		#endregion

		#region SMS Şablonları

		public async Task<IEnumerable<SmsSablonu>> GetSmsSablonlariAsync()
		{
			using var connection = new SqliteConnection(_connectionString);
			return await connection.QueryAsync<SmsSablonu>(
				"SELECT * FROM SmsSablonu WHERE Aktif = 1 ORDER BY Kategori, SablonAdi");
		}

		public async Task<SmsSablonu?> GetSmsSablonuAsync(int id)
		{
			return await _smsSablonuRepository.GetByIdAsync(id);
		}

		public async Task<int> CreateSmsSablonuAsync(SmsSablonu sablon)
		{
			if (sablon.VarsayilanMi)
			{
				await SetAllTemplateDefaultToFalseAsync(sablon.Kategori);
			}

			return await _smsSablonuRepository.InsertAsync(sablon);
		}

		public async Task<bool> UpdateSmsSablonuAsync(SmsSablonu sablon)
		{
			if (sablon.VarsayilanMi)
			{
				await SetAllTemplateDefaultToFalseAsync(sablon.Kategori);
			}

			sablon.GuncellemeTarihi = DateTime.Now;
			return await _smsSablonuRepository.UpdateAsync(sablon);
		}

		public async Task<bool> DeleteSmsSablonuAsync(int id)
		{
			return await _smsSablonuRepository.DeleteAsync(id);
		}

		#endregion

		#region SMS Geçmişi

		public async Task<IEnumerable<SmsGecmisi>> GetSmsGecmisiAsync(DateTime? baslangic = null, DateTime? bitis = null, int? cariId = null)
		{
			using var connection = new SqliteConnection(_connectionString);

			var whereClause = "WHERE 1=1";
			var parameters = new DynamicParameters();

			if (baslangic.HasValue)
			{
				whereClause += " AND DATE(OlusturmaTarihi) >= DATE(@Baslangic)";
				parameters.Add("Baslangic", baslangic.Value.ToString("yyyy-MM-dd"));
			}

			if (bitis.HasValue)
			{
				whereClause += " AND DATE(OlusturmaTarihi) <= DATE(@Bitis)";
				parameters.Add("Bitis", bitis.Value.ToString("yyyy-MM-dd"));
			}

			if (cariId.HasValue)
			{
				whereClause += " AND CariId = @CariId";
				parameters.Add("CariId", cariId.Value);
			}

			return await connection.QueryAsync<SmsGecmisi>($@"
                SELECT * FROM SmsGecmisi 
                {whereClause}
                ORDER BY OlusturmaTarihi DESC
                LIMIT 1000", parameters);
		}

		public async Task<SmsGecmisi?> GetSmsDetayAsync(int id)
		{
			return await _smsGecmisiRepository.GetByIdAsync(id);
		}

		#endregion

		#region Kredi Bakiye

		public async Task<decimal> GetSmsKrediAsync()
		{
			var ayarlar = await GetVarsayilanSmsAyarlariAsync();
			if (ayarlar == null) return 0;

			try
			{
				switch (ayarlar.SaglaciAdi.ToLower())
				{
					case "netgsm":
						return await GetNetGsmKrediAsync(ayarlar);
					case "iletimerkezi":
						return await GetIletimMerkeziKrediAsync(ayarlar);
					default:
						return 0;
				}
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "SMS kredi sorgulanamadı");
				return 0;
			}
		}

		private async Task<decimal> GetNetGsmKrediAsync(SmsAyarlari ayarlar)
		{
			var url = "https://api.netgsm.com.tr/balance/list/get";
			var parameters = new Dictionary<string, string>
			{
				["usercode"] = ayarlar.KullaniciAdi,
				["password"] = DecryptPassword(ayarlar.Sifre)
			};

			var response = await SendHttpRequestAsync(url, parameters);
			return decimal.TryParse(response, out var kredi) ? kredi : 0;
		}

		private async Task<decimal> GetIletimMerkeziKrediAsync(SmsAyarlari ayarlar)
		{
			// İletim Merkezi kredi sorgulama API'si
			return 0; // Implement according to provider API
		}

		#endregion

		#region Private Methods

		private async Task SetAllDefaultToFalseAsync()
		{
			using var connection = new SqliteConnection(_connectionString);
			await connection.ExecuteAsync("UPDATE SmsAyarlari SET VarsayilanMi = 0");
		}

		private async Task SetAllTemplateDefaultToFalseAsync(string kategori)
		{
			using var connection = new SqliteConnection(_connectionString);
			await connection.ExecuteAsync(
				"UPDATE SmsSablonu SET VarsayilanMi = 0 WHERE Kategori = @Kategori",
				new { Kategori = kategori });
		}

		private string EncryptPassword(string password)
		{
			var bytes = Encoding.UTF8.GetBytes(password);
			var encrypted = Convert.ToBase64String(bytes);
			return $"ENCRYPTED:{encrypted}";
		}

		private string DecryptPassword(string encryptedPassword)
		{
			if (!encryptedPassword.StartsWith("ENCRYPTED:"))
				return encryptedPassword;

			var encrypted = encryptedPassword.Substring(10);
			var bytes = Convert.FromBase64String(encrypted);
			return Encoding.UTF8.GetString(bytes);
		}

		private string CleanPhoneNumber(string telefon)
		{
			// Türkiye telefon numarası formatına çevir
			var temiz = telefon.Replace(" ", "").Replace("-", "").Replace("(", "").Replace(")", "");

			if (temiz.StartsWith("0"))
				temiz = "90" + temiz.Substring(1);
			else if (!temiz.StartsWith("90"))
				temiz = "90" + temiz;

			return temiz;
		}

		private bool IsValidPhoneNumber(string telefon)
		{
			return telefon.Length >= 12 && telefon.All(char.IsDigit) && telefon.StartsWith("90");
		}

		private async Task<string> SendHttpRequestAsync(string url, Dictionary<string, string> parameters)
		{
			var queryString = string.Join("&", parameters.Select(p => $"{p.Key}={Uri.EscapeDataString(p.Value)}"));
			var fullUrl = $"{url}?{queryString}";

			var response = await _httpClient.GetAsync(fullUrl);
			return await response.Content.ReadAsStringAsync();
		}

		private string GetNetGsmErrorMessage(string errorCode)
		{
			return errorCode switch
			{
				"01" => "Mesaj gönderildi",
				"02" => "Mesaj gönderilmedi",
				"20" => "Post metodu kullanılmalı",
				"30" => "Geçersiz kullanıcı adı/şifre",
				"40" => "Kredi yetersiz",
				"50" => "Geçersiz telefon numarası",
				"60" => "Mesaj metni boş",
				"70" => "Başlık onaylanmamış",
				_ => $"Bilinmeyen hata: {errorCode}"
			};
		}

		#endregion
	}

	// Helper Classes
	public class SmsAlici
	{
		public string Telefon { get; set; }
		public string Ad { get; set; }
		public int? CariId { get; set; }
	}
}
