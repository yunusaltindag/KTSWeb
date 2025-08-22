using Dapper;
using KTSWeb.Data;
using KTSWeb.Exceptions;
using KTSWeb.Models.Entities;
using Microsoft.Data.Sqlite;
using System.Net;
using System.Net.Mail;
using System.Text;

namespace KTSWeb.Services
{
	public interface IMailService
	{
		// Mail Gönderme
		Task<bool> SendMailAsync(string alici, string konu, string icerik, string? aliciAdi = null, List<string>? ekDosyalar = null);
		Task<bool> SendBulkMailAsync(List<MailAlici> alicilar, string konu, string icerik, int? kampanyaId = null);
		Task<bool> SendTemplateMailAsync(string alici, int sablonId, Dictionary<string, string>? degiskenler = null, string? aliciAdi = null);

		// Mail Ayarları
		Task<MailAyarlari?> GetVarsayilanMailAyarlariAsync();
		Task<IEnumerable<MailAyarlari>> GetMailAyarlariAsync();
		Task<int> CreateMailAyarlariAsync(MailAyarlari ayarlar);
		Task<bool> UpdateMailAyarlariAsync(MailAyarlari ayarlar);
		Task<bool> DeleteMailAyarlariAsync(int id);
		Task<bool> TestMailConnectionAsync(MailAyarlari ayarlar);

		// Mail Şablonları
		Task<IEnumerable<MailSablonu>> GetMailSablonlariAsync();
		Task<MailSablonu?> GetMailSablonuAsync(int id);
		Task<int> CreateMailSablonuAsync(MailSablonu sablon);
		Task<bool> UpdateMailSablonuAsync(MailSablonu sablon);
		Task<bool> DeleteMailSablonuAsync(int id);

		// Mail Geçmişi
		Task<IEnumerable<MailGecmisi>> GetMailGecmisiAsync(DateTime? baslangic = null, DateTime? bitis = null, int? cariId = null);
		Task<MailGecmisi?> GetMailDetayAsync(int id);
		Task<bool> MarkAsReadAsync(int id);
	}

	public class MailService : IMailService
	{
		private readonly string _connectionString;
		private readonly IRepository<MailAyarlari> _mailAyarlariRepository;
		private readonly IRepository<MailSablonu> _mailSablonuRepository;
		private readonly IRepository<MailGecmisi> _mailGecmisiRepository;
		private readonly ILogger<MailService> _logger;
		private readonly IConfiguration _configuration;

		public MailService(
			string connectionString,
			IRepository<MailAyarlari> mailAyarlariRepository,
			IRepository<MailSablonu> mailSablonuRepository,
			IRepository<MailGecmisi> mailGecmisiRepository,
			ILogger<MailService> logger,
			IConfiguration configuration)
		{
			_connectionString = connectionString;
			_mailAyarlariRepository = mailAyarlariRepository;
			_mailSablonuRepository = mailSablonuRepository;
			_mailGecmisiRepository = mailGecmisiRepository;
			_logger = logger;
			_configuration = configuration;
		}

		#region Mail Gönderme

		public async Task<bool> SendMailAsync(string alici, string konu, string icerik, string? aliciAdi = null, List<string>? ekDosyalar = null)
		{
			var mailAyarlari = await GetVarsayilanMailAyarlariAsync();
			if (mailAyarlari == null)
			{
				throw new BusinessLogicException("Varsayılan mail ayarları bulunamadı");
			}

			var gecmis = new MailGecmisi
			{
				AliciEmail = alici,
				AliciAdi = aliciAdi ?? alici,
				Konu = konu,
				Icerik = icerik,
				EkDosyalar = ekDosyalar != null ? System.Text.Json.JsonSerializer.Serialize(ekDosyalar) : null,
				Durum = "Beklemede",
				GonderenKullaniciId = 1 // Session'dan alınacak
			};

			var gecmisId = await _mailGecmisiRepository.InsertAsync(gecmis);

			try
			{
				await SendMailInternalAsync(mailAyarlari, alici, konu, icerik, aliciAdi, ekDosyalar);

				// Başarılı olarak güncelle
				gecmis.Id = gecmisId;
				gecmis.Durum = "Gönderildi";
				gecmis.GonderimTarihi = DateTime.Now;
				await _mailGecmisiRepository.UpdateAsync(gecmis);

				_logger.LogInformation("Mail başarıyla gönderildi: {Alici}", alici);
				return true;
			}
			catch (Exception ex)
			{
				// Hata olarak güncelle
				gecmis.Id = gecmisId;
				gecmis.Durum = "Hata";
				gecmis.HataMesaji = ex.Message;
				await _mailGecmisiRepository.UpdateAsync(gecmis);

				_logger.LogError(ex, "Mail gönderimi başarısız: {Alici}", alici);
				throw new BusinessLogicException($"Mail gönderilemedi: {ex.Message}");
			}
		}

		public async Task<bool> SendBulkMailAsync(List<MailAlici> alicilar, string konu, string icerik, int? kampanyaId = null)
		{
			var mailAyarlari = await GetVarsayilanMailAyarlariAsync();
			if (mailAyarlari == null)
			{
				throw new BusinessLogicException("Varsayılan mail ayarları bulunamadı");
			}

			var basariliSayisi = 0;
			var hataliSayisi = 0;

			foreach (var alici in alicilar)
			{
				try
				{
					var gecmis = new MailGecmisi
					{
						AliciEmail = alici.Email,
						AliciAdi = alici.Ad,
						Konu = konu,
						Icerik = icerik,
						Durum = "Beklemede",
						CariId = alici.CariId,
						KampanyaId = kampanyaId,
						MailTuru = "Kampanya",
						GonderenKullaniciId = 1
					};

					var gecmisId = await _mailGecmisiRepository.InsertAsync(gecmis);

					await SendMailInternalAsync(mailAyarlari, alici.Email, konu, icerik, alici.Ad);

					gecmis.Id = gecmisId;
					gecmis.Durum = "Gönderildi";
					gecmis.GonderimTarihi = DateTime.Now;
					await _mailGecmisiRepository.UpdateAsync(gecmis);

					basariliSayisi++;

					// Rate limiting - saniyede 2 mail
					await Task.Delay(500);
				}
				catch (Exception ex)
				{
					hataliSayisi++;
					_logger.LogError(ex, "Toplu mail hatası: {Email}", alici.Email);
				}
			}

			_logger.LogInformation("Toplu mail tamamlandı. Başarılı: {Basarili}, Hatalı: {Hatali}",
				basariliSayisi, hataliSayisi);

			return basariliSayisi > 0;
		}

		public async Task<bool> SendTemplateMailAsync(string alici, int sablonId, Dictionary<string, string>? degiskenler = null, string? aliciAdi = null)
		{
			var sablon = await _mailSablonuRepository.GetByIdAsync(sablonId);
			if (sablon == null)
			{
				throw new KeyNotFoundException("Mail şablonu bulunamadı");
			}

			var konu = sablon.Konu ?? "";
			var icerik = sablon.HtmlIcerik;

			// Değişkenleri değiştir
			if (degiskenler != null)
			{
				foreach (var degisken in degiskenler)
				{
					konu = konu.Replace($"{{{degisken.Key}}}", degisken.Value);
					icerik = icerik.Replace($"{{{degisken.Key}}}", degisken.Value);
				}
			}

			return await SendMailAsync(alici, konu, icerik, aliciAdi);
		}

		private async Task SendMailInternalAsync(MailAyarlari ayarlar, string alici, string konu, string icerik, string? aliciAdi = null, List<string>? ekDosyalar = null)
		{
			using var client = new SmtpClient(ayarlar.SmtpSunucu, ayarlar.SmtpPort)
			{
				EnableSsl = ayarlar.SslKullan,
				Credentials = new NetworkCredential(ayarlar.EmailAdresi, DecryptPassword(ayarlar.Sifre))
			};

			var message = new MailMessage
			{
				From = new MailAddress(ayarlar.EmailAdresi, ayarlar.GonderenAdi ?? ayarlar.EmailAdresi),
				Subject = konu,
				Body = icerik,
				IsBodyHtml = true,
				BodyEncoding = Encoding.UTF8,
				SubjectEncoding = Encoding.UTF8
			};

			message.To.Add(new MailAddress(alici, aliciAdi ?? alici));

			// Ek dosyalar
			if (ekDosyalar != null)
			{
				foreach (var dosya in ekDosyalar)
				{
					if (File.Exists(dosya))
					{
						message.Attachments.Add(new Attachment(dosya));
					}
				}
			}

			await client.SendMailAsync(message);
			message.Dispose();
		}

		#endregion

		#region Mail Ayarları

		public async Task<MailAyarlari?> GetVarsayilanMailAyarlariAsync()
		{
			using var connection = new SqliteConnection(_connectionString);
			return await connection.QueryFirstOrDefaultAsync<MailAyarlari>(
				"SELECT * FROM MailAyarlari WHERE VarsayilanMi = 1 AND Aktif = 1");
		}

		public async Task<IEnumerable<MailAyarlari>> GetMailAyarlariAsync()
		{
			using var connection = new SqliteConnection(_connectionString);
			return await connection.QueryAsync<MailAyarlari>(
				"SELECT * FROM MailAyarlari WHERE Aktif = 1 ORDER BY VarsayilanMi DESC, ProfilAdi");
		}

		public async Task<int> CreateMailAyarlariAsync(MailAyarlari ayarlar)
		{
			// Şifreyi şifrele
			ayarlar.Sifre = EncryptPassword(ayarlar.Sifre);

			// Eğer varsayılan olarak işaretlenmişse, diğerlerini false yap
			if (ayarlar.VarsayilanMi)
			{
				await SetAllDefaultToFalseAsync();
			}

			return await _mailAyarlariRepository.InsertAsync(ayarlar);
		}

		public async Task<bool> UpdateMailAyarlariAsync(MailAyarlari ayarlar)
		{
			// Şifre değiştirilmişse şifrele
			if (!string.IsNullOrEmpty(ayarlar.Sifre) && !ayarlar.Sifre.StartsWith("ENCRYPTED:"))
			{
				ayarlar.Sifre = EncryptPassword(ayarlar.Sifre);
			}

			if (ayarlar.VarsayilanMi)
			{
				await SetAllDefaultToFalseAsync();
			}

			ayarlar.GuncellemeTarihi = DateTime.Now;
			return await _mailAyarlariRepository.UpdateAsync(ayarlar);
		}

		public async Task<bool> DeleteMailAyarlariAsync(int id)
		{
			return await _mailAyarlariRepository.DeleteAsync(id);
		}

		public async Task<bool> TestMailConnectionAsync(MailAyarlari ayarlar)
		{
			try
			{
				var testSifre = ayarlar.Sifre.StartsWith("ENCRYPTED:") ?
					DecryptPassword(ayarlar.Sifre) : ayarlar.Sifre;

				using var client = new SmtpClient(ayarlar.SmtpSunucu, ayarlar.SmtpPort)
				{
					EnableSsl = ayarlar.SslKullan,
					Credentials = new NetworkCredential(ayarlar.EmailAdresi, testSifre)
				};

				// Test mesajı gönder
				var message = new MailMessage
				{
					From = new MailAddress(ayarlar.EmailAdresi),
					Subject = "KTS Web - Mail Bağlantı Testi",
					Body = "Bu bir test mesajıdır. Mail ayarlarınız doğru şekilde yapılandırılmış.",
					IsBodyHtml = false
				};

				message.To.Add(ayarlar.EmailAdresi);
				await client.SendMailAsync(message);
				message.Dispose();

				return true;
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Mail bağlantı testi başarısız: {Email}", ayarlar.EmailAdresi);
				return false;
			}
		}

		#endregion

		#region Mail Şablonları

		public async Task<IEnumerable<MailSablonu>> GetMailSablonlariAsync()
		{
			using var connection = new SqliteConnection(_connectionString);
			return await connection.QueryAsync<MailSablonu>(
				"SELECT * FROM MailSablonu WHERE Aktif = 1 ORDER BY Kategori, SablonAdi");
		}

		public async Task<MailSablonu?> GetMailSablonuAsync(int id)
		{
			return await _mailSablonuRepository.GetByIdAsync(id);
		}

		public async Task<int> CreateMailSablonuAsync(MailSablonu sablon)
		{
			if (sablon.VarsayilanMi)
			{
				await SetAllTemplateDefaultToFalseAsync(sablon.Kategori);
			}

			return await _mailSablonuRepository.InsertAsync(sablon);
		}

		public async Task<bool> UpdateMailSablonuAsync(MailSablonu sablon)
		{
			if (sablon.VarsayilanMi)
			{
				await SetAllTemplateDefaultToFalseAsync(sablon.Kategori);
			}

			sablon.GuncellemeTarihi = DateTime.Now;
			return await _mailSablonuRepository.UpdateAsync(sablon);
		}

		public async Task<bool> DeleteMailSablonuAsync(int id)
		{
			return await _mailSablonuRepository.DeleteAsync(id);
		}

		#endregion

		#region Mail Geçmişi

		public async Task<IEnumerable<MailGecmisi>> GetMailGecmisiAsync(DateTime? baslangic = null, DateTime? bitis = null, int? cariId = null)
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

			return await connection.QueryAsync<MailGecmisi>($@"
                SELECT * FROM MailGecmisi 
                {whereClause}
                ORDER BY OlusturmaTarihi DESC
                LIMIT 1000", parameters);
		}

		public async Task<MailGecmisi?> GetMailDetayAsync(int id)
		{
			return await _mailGecmisiRepository.GetByIdAsync(id);
		}

		public async Task<bool> MarkAsReadAsync(int id)
		{
			using var connection = new SqliteConnection(_connectionString);
			var result = await connection.ExecuteAsync(
				"UPDATE MailGecmisi SET GuncellemeTarihi = @Now WHERE Id = @Id",
				new { Now = DateTime.Now, Id = id });
			return result > 0;
		}

		#endregion

		#region Private Methods

		private async Task SetAllDefaultToFalseAsync()
		{
			using var connection = new SqliteConnection(_connectionString);
			await connection.ExecuteAsync("UPDATE MailAyarlari SET VarsayilanMi = 0");
		}

		private async Task SetAllTemplateDefaultToFalseAsync(string kategori)
		{
			using var connection = new SqliteConnection(_connectionString);
			await connection.ExecuteAsync(
				"UPDATE MailSablonu SET VarsayilanMi = 0 WHERE Kategori = @Kategori",
				new { Kategori = kategori });
		}

		private string EncryptPassword(string password)
		{
			// Basit şifreleme - üretimde daha güvenli yöntem kullanın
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

		#endregion
	}

	// Helper Classes
	public class MailAlici
	{
		public string Email { get; set; }
		public string Ad { get; set; }
		public int? CariId { get; set; }
	}
}