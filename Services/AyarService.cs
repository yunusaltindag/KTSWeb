using Dapper;
using KTSWeb.Data;
using KTSWeb.Models.Entities;
using KTSWeb.Models.ViewModels;
using Microsoft.Data.Sqlite;
using System.Globalization;

namespace KTSWeb.Services
{
	public class AyarService : IAyarService
	{
		private readonly IRepository<Ayar> _ayarRepository;
		private readonly string _connectionString;
		private readonly IWebHostEnvironment _webHostEnvironment;
		private readonly ILogger<AyarService> _logger;

		public AyarService(
			IRepository<Ayar> ayarRepository,
			string connectionString,
			IWebHostEnvironment webHostEnvironment,
			ILogger<AyarService> logger)
		{
			_ayarRepository = ayarRepository;
			_connectionString = connectionString;
			_webHostEnvironment = webHostEnvironment;
			_logger = logger;
		}

		public async Task<string> GetAyarAsync(string anahtar)
		{
			
				using var connection = new SqliteConnection(_connectionString);
				var ayar = await connection.QueryFirstOrDefaultAsync<Ayar>(
					"SELECT * FROM Ayar WHERE Anahtar = @anahtar AND Aktif = 1",
					new { anahtar });

				return ayar?.Deger;
			
		}

		public async Task<T> GetAyarAsync<T>(string anahtar, T varsayilan = default(T))
		{
			try
			{
				var deger = await GetAyarAsync(anahtar);
				if (string.IsNullOrEmpty(deger))
					return varsayilan;

				if (typeof(T) == typeof(bool))
				{
					return (T)(object)bool.Parse(deger);
				}
				else if (typeof(T) == typeof(int))
				{
					return (T)(object)int.Parse(deger);
				}
				else if (typeof(T) == typeof(decimal))
				{
					return (T)(object)decimal.Parse(deger, CultureInfo.InvariantCulture);
				}
				else if (typeof(T) == typeof(TimeSpan))
				{
					return (T)(object)TimeSpan.Parse(deger);
				}

				return (T)(object)deger;
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Ayar convert edilirken hata: {Anahtar}", anahtar);
				return varsayilan;
			}
		}

		public async Task SetAyarAsync(string anahtar, string deger, string kategori = "Genel", string aciklama = "")
		{
			try
			{
				using var connection = new SqliteConnection(_connectionString);

				var mevcutAyar = await connection.QueryFirstOrDefaultAsync<Ayar>(
					"SELECT * FROM Ayar WHERE Anahtar = @anahtar", new { anahtar });

				if (mevcutAyar != null)
				{
					await connection.ExecuteAsync(@"
                        UPDATE Ayar 
                        SET Deger = @deger, GuncellemeTarihi = @guncellemeTarihi 
                        WHERE Anahtar = @anahtar",
						new { deger, guncellemeTarihi = DateTime.Now, anahtar });
				}
				else
				{
					var yeniAyar = new Ayar
					{
						Anahtar = anahtar,
						Deger = deger,
						Kategori = kategori,
						Aciklama = aciklama,
						Tip = "text"
					};
					await _ayarRepository.InsertAsync(yeniAyar);
				}
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Ayar kaydedilirken hata: {Anahtar}", anahtar);
				throw;
			}
		}

		public async Task<AyarlarViewModel> GetAyarlarViewModelAsync()
		{
			return new AyarlarViewModel
			{
				FirmaAdi = await GetAyarAsync("FirmaAdi", "Şirket Adı"),
				FirmaAdres = await GetAyarAsync("FirmaAdres"),
				FirmaTelefon = await GetAyarAsync("FirmaTelefon"),
				FirmaEmail = await GetAyarAsync("FirmaEmail"),
				FirmaWebsite = await GetAyarAsync("FirmaWebsite"),
				VergiNo = await GetAyarAsync("VergiNo"),
				VergiDairesi = await GetAyarAsync("VergiDairesi"),
				MevcutLogo = await GetAyarAsync("Logo"),
				FaturaAciklama = await GetAyarAsync("FaturaAciklama"),
				OtomatikDovizGuncelle = await GetAyarAsync<bool>("OtomatikDovizGuncelle", true),
				DovizGuncellemeSaati = await GetAyarAsync<TimeSpan>("DovizGuncellemeSaati", new TimeSpan(14, 30, 0)),
				VarsayilanDoviz = await GetAyarAsync("VarsayilanDoviz", "TRY"),
				VarsayilanKdv = await GetAyarAsync<decimal>("VarsayilanKdv", 20),
				SayfaBasinaKayit = await GetAyarAsync<int>("SayfaBasinaKayit", 25),
				Tema = await GetAyarAsync("Tema", "light")
			};
		}

		public async Task SaveAyarlarAsync(AyarlarViewModel model)
		{
			await SetAyarAsync("FirmaAdi", model.FirmaAdi, "Firma", "Firma adı");
			await SetAyarAsync("FirmaAdres", model.FirmaAdres ?? "", "Firma", "Firma adresi");
			await SetAyarAsync("FirmaTelefon", model.FirmaTelefon ?? "", "Firma", "Firma telefonu");
			await SetAyarAsync("FirmaEmail", model.FirmaEmail ?? "", "Firma", "Firma e-postası");
			await SetAyarAsync("FirmaWebsite", model.FirmaWebsite ?? "", "Firma", "Firma web sitesi");
			await SetAyarAsync("VergiNo", model.VergiNo ?? "", "Firma", "Vergi numarası");
			await SetAyarAsync("VergiDairesi", model.VergiDairesi ?? "", "Firma", "Vergi dairesi");
			await SetAyarAsync("FaturaAciklama", model.FaturaAciklama ?? "", "Firma", "Fatura açıklama");

			// Logo dosyası varsa kaydet
			if (model.LogoFile != null)
			{
				var logoPath = await SaveLogoAsync(model.LogoFile);
				await SetAyarAsync("Logo", logoPath, "Firma", "Firma logosu");
			}

			await SetAyarAsync("OtomatikDovizGuncelle", model.OtomatikDovizGuncelle.ToString(), "Döviz", "Otomatik güncelleme");
			await SetAyarAsync("DovizGuncellemeSaati", model.DovizGuncellemeSaati.ToString(), "Döviz", "Güncelleme saati");
			await SetAyarAsync("VarsayilanDoviz", model.VarsayilanDoviz, "Döviz", "Varsayılan para birimi");
			await SetAyarAsync("VarsayilanKdv", model.VarsayilanKdv.ToString(CultureInfo.InvariantCulture), "Sistem", "Varsayılan KDV oranı");
			await SetAyarAsync("SayfaBasinaKayit", model.SayfaBasinaKayit.ToString(), "Sistem", "Sayfa başına kayıt");
			await SetAyarAsync("Tema", model.Tema, "Sistem", "Uygulama teması");
		}

		public async Task<IEnumerable<Ayar>> GetKategoriyeGoreAyarlarAsync(string kategori)
		{
			using var connection = new SqliteConnection(_connectionString);
			return await connection.QueryAsync<Ayar>(
				"SELECT * FROM Ayar WHERE Kategori = @kategori AND Aktif = 1 ORDER BY Anahtar",
				new { kategori });
		}

		private async Task<string> SaveLogoAsync(IFormFile logoFile)
		{
			try
			{
				var uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "logos");
				Directory.CreateDirectory(uploadsFolder);

				var fileName = $"logo_{DateTime.Now:yyyyMMddHHmmss}{Path.GetExtension(logoFile.FileName)}";
				var filePath = Path.Combine(uploadsFolder, fileName);

				using var stream = new FileStream(filePath, FileMode.Create);
				await logoFile.CopyToAsync(stream);

				return $"/uploads/logos/{fileName}";
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Logo kaydedilirken hata oluştu");
				throw;
			}
		}

		public async Task<bool> LoadDefaultSettingsAsync()
		{
			try
			{
				var varsayilanAyarlar = new Dictionary<string, (string deger, string kategori, string aciklama)>
				{
					{"FirmaAdi", ("KTS Web Yazılım", "Firma", "Firma adı")},
					{"FirmaAdres", ("", "Firma", "Firma adresi")},
					{"FirmaTelefon", ("", "Firma", "Firma telefonu")},
					{"FirmaEmail", ("", "Firma", "Firma e-postası")},
					{"VarsayilanDoviz", ("TRY", "Döviz", "Varsayılan para birimi")},
					{"VarsayilanKdv", ("20", "Sistem", "Varsayılan KDV oranı")},
					{"SayfaBasinaKayit", ("25", "Sistem", "Sayfa başına kayıt")},
					{"OtomatikDovizGuncelle", ("true", "Döviz", "Otomatik güncelleme")},
					{"DovizGuncellemeSaati", ("14:30:00", "Döviz", "Güncelleme saati")},
					{"Tema", ("light", "Sistem", "Uygulama teması")}
				};

				foreach (var ayar in varsayilanAyarlar)
				{
					var mevcut = await GetAyarAsync(ayar.Key);
					if (string.IsNullOrEmpty(mevcut))
					{
						await SetAyarAsync(ayar.Key, ayar.Value.deger, ayar.Value.kategori, ayar.Value.aciklama);
					}
				}

				return true;
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Varsayılan ayarlar yüklenirken hata oluştu");
				return false;
			}
		}
	}

}
