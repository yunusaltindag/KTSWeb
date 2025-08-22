using Dapper;
using KTSWeb.Data;
using KTSWeb.Models.Entities;
using KTSWeb.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;

namespace KTSWeb.Controllers
{
	public class StokController : Controller
	{
		private readonly IRepository<Stok> _stokRepository;
		private readonly IRepository<StokKategori> _kategoriRepository;
		private readonly string _connectionString;
		private readonly IWebHostEnvironment _webHostEnvironment;
		private readonly ILogger<StokController> _logger;

		public StokController(
			IRepository<Stok> stokRepository,
			IRepository<StokKategori> kategoriRepository,
			string connectionString,
			IWebHostEnvironment webHostEnvironment,
			ILogger<StokController> logger)
		{
			_stokRepository = stokRepository;
			_kategoriRepository = kategoriRepository;
			_connectionString = connectionString;
			_webHostEnvironment = webHostEnvironment;
			_logger = logger;
		}

		public async Task<IActionResult> Index(string search = "", int? kategori = null, string durum = "", int page = 1)
		{
			using var connection = new SqliteConnection(_connectionString);

			var whereClause = "WHERE 1=1";
			var parameters = new DynamicParameters();

			if (!string.IsNullOrEmpty(search))
			{
				whereClause += " AND (s.StokKodu LIKE @search OR s.StokAdi LIKE @search OR s.Barkod LIKE @search OR s.Marka LIKE @search)";
				parameters.Add("search", $"%{search}%");
			}

			if (kategori.HasValue)
			{
				whereClause += " AND s.KategoriId = @kategori";
				parameters.Add("kategori", kategori.Value);
			}

			if (!string.IsNullOrEmpty(durum))
			{
				switch (durum)
				{
					case "kritik":
						whereClause += " AND s.MevcutMiktar <= s.MinimumStok";
						break;
					case "fazla":
						whereClause += " AND s.MevcutMiktar >= s.MaksimumStok";
						break;
					case "aktif":
						whereClause += " AND s.Aktif = 1";
						break;
					case "pasif":
						whereClause += " AND s.Aktif = 0";
						break;
				}
			}

			var sql = $@"
                SELECT s.* FROM Stok s
                LEFT JOIN StokKategori k ON s.KategoriId = k.Id
                {whereClause}
                ORDER BY s.StokAdi
                LIMIT 50 OFFSET @offset";

			parameters.Add("offset", (page - 1) * 50);

			// Sadece Stok entity'lerini al
			var stoklar = await connection.QueryAsync<Stok>(sql, parameters);

			// İstatistikler
			var stats = await GetStokStatistics();

			// Kategoriler
			ViewBag.Kategoriler = await _kategoriRepository.GetAllAsync();
			ViewBag.Search = search;
			ViewBag.SelectedKategori = kategori;
			ViewBag.SelectedDurum = durum;
			ViewBag.Stats = stats;
			ViewBag.Page = page;

			return View(stoklar);
		}

		public async Task<IActionResult> Create()
		{
			ViewBag.Kategoriler = await _kategoriRepository.GetAllAsync();
			ViewBag.Birimler = GetBirimler();

			var model = new StokViewModel
			{
				StokKodu = await GenerateStokKodu(),
				KdvOrani = 20
			};

			return View(model);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Create(StokViewModel s)
		{
			if (ModelState.IsValid)
			{
				try
				{
					// Resim kaydet
					if (s.ResimFile != null)
					{
						s.MevcutResim = await SaveImageAsync(s.ResimFile);
					}

					var stok = new Stok
					{
						StokKodu = s.StokKodu,
						StokAdi = s.StokAdi,
						Barkod = s.Barkod,
						KategoriId = s.KategoriId,
						Marka = s.Marka,
						Model = s.Model,
						Birimi = s.Birimi,
						AlisFiyati = s.AlisFiyati,
						SatisFiyati = s.SatisFiyati,
						KdvOrani = s.KdvOrani,
						MevcutMiktar = s.MevcutMiktar,
						MinimumStok = s.MinimumStok,
						MaksimumStok = s.MaksimumStok,
						RafKodu = s.RafKodu,
						Agirlik = s.Agirlik,
						Boyutlar = s.Boyutlar,
						SonKullanmaTarihi = s.SonKullanmaTarihi,
						SeriNo = s.SeriNo,
						Aciklama = s.Aciklama,
						StokResmi = s.MevcutResim,
						TakipEt = s.TakipEt,
						Aktif = s.Aktif
					};

					await _stokRepository.InsertAsync(stok);
					TempData["Success"] = "Stok başarıyla oluşturuldu.";
					return RedirectToAction(nameof(Index));
				}
				catch (Exception ex)
				{
					_logger.LogError(ex, "Stok oluşturulurken hata");
					TempData["Error"] = "Stok oluşturulurken bir hata oluştu.";
				}
			}

			ViewBag.Kategoriler = await _kategoriRepository.GetAllAsync();
			ViewBag.Birimler = GetBirimler();
			return View(s);
		}

		public async Task<IActionResult> Edit(int id)
		{
			var stok = await _stokRepository.GetByIdAsync(id);
			if (stok == null)
				return NotFound();

			var model = new StokViewModel
			{
				Id = stok.Id,
				StokKodu = stok.StokKodu,
				StokAdi = stok.StokAdi,
				Barkod = stok.Barkod,
				KategoriId = stok.KategoriId,
				Marka = stok.Marka,
				Model = stok.Model,
				Birimi = stok.Birimi,
				AlisFiyati = stok.AlisFiyati,
				SatisFiyati = stok.SatisFiyati,
				KdvOrani = stok.KdvOrani,
				MevcutMiktar = stok.MevcutMiktar,
				MinimumStok = stok.MinimumStok,
				MaksimumStok = stok.MaksimumStok,
				RafKodu = stok.RafKodu,
				Agirlik = stok.Agirlik,
				Boyutlar = stok.Boyutlar,
				SonKullanmaTarihi = stok.SonKullanmaTarihi,
				SeriNo = stok.SeriNo,
				Aciklama = stok.Aciklama,
				MevcutResim = stok.StokResmi,
				TakipEt = stok.TakipEt,
				Aktif = stok.Aktif
			};

			ViewBag.Kategoriler = await _kategoriRepository.GetAllAsync();
			ViewBag.Birimler = GetBirimler();
			return View(model);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Edit(StokViewModel model)
		{
			if (ModelState.IsValid)
			{
				try
				{
					var stok = await _stokRepository.GetByIdAsync(model.Id);
					if (stok == null)
						return NotFound();

					// Yeni resim varsa kaydet
					if (model.ResimFile != null)
					{
						// Eski resmi sil
						if (!string.IsNullOrEmpty(stok.StokResmi))
						{
							DeleteImage(stok.StokResmi);
						}
						model.MevcutResim = await SaveImageAsync(model.ResimFile);
					}

					stok.StokKodu = model.StokKodu;
					stok.StokAdi = model.StokAdi;
					stok.Barkod = model.Barkod;
					stok.KategoriId = model.KategoriId;
					stok.Marka = model.Marka;
					stok.Model = model.Model;
					stok.Birimi = model.Birimi;
					stok.AlisFiyati = model.AlisFiyati;
					stok.SatisFiyati = model.SatisFiyati;
					stok.KdvOrani = model.KdvOrani;
					stok.MevcutMiktar = model.MevcutMiktar;
					stok.MinimumStok = model.MinimumStok;
					stok.MaksimumStok = model.MaksimumStok;
					stok.RafKodu = model.RafKodu;
					stok.Agirlik = model.Agirlik;
					stok.Boyutlar = model.Boyutlar;
					stok.SonKullanmaTarihi = model.SonKullanmaTarihi;
					stok.SeriNo = model.SeriNo;
					stok.Aciklama = model.Aciklama;
					stok.TakipEt = model.TakipEt;
					stok.Aktif = model.Aktif;
					stok.GuncellemeTarihi = DateTime.Now;

					if (!string.IsNullOrEmpty(model.MevcutResim))
					{
						stok.StokResmi = model.MevcutResim;
					}

					await _stokRepository.UpdateAsync(stok);
					TempData["Success"] = "Stok başarıyla güncellendi.";
					return RedirectToAction(nameof(Index));
				}
				catch (Exception ex)
				{
					_logger.LogError(ex, "Stok güncellenirken hata");
					TempData["Error"] = "Stok güncellenirken bir hata oluştu.";
				}
			}

			ViewBag.Kategoriler = await _kategoriRepository.GetAllAsync();
			ViewBag.Birimler = GetBirimler();
			return View(model);
		}

		public async Task<IActionResult> Details(int id)
		{
			using var connection = new SqliteConnection(_connectionString);

			var stok = await connection.QueryFirstOrDefaultAsync(@"
                SELECT s.*, k.KategoriAdi, k.Renk as KategoriRenk, k.Ikon as KategoriIkon
                FROM Stok s
                LEFT JOIN StokKategori k ON s.KategoriId = k.Id
                WHERE s.Id = @id", new { id });

			if (stok == null)
				return NotFound();

			return View(stok);
		}

		[HttpPost]
		public async Task<IActionResult> TopluIslem([FromBody] TopluStokViewModel model)
		{
			try
			{
				if (!model.SecilenStoklar.Any())
				{
					return Json(new { success = false, message = "Stok seçilmedi!" });
				}

				using var connection = new SqliteConnection(_connectionString);

				switch (model.Islem)
				{
					case "fiyat-guncelle":
						await TopluFiyatGuncelle(connection, model);
						break;
					case "kategori-degistir":
						await TopluKategoriDegistir(connection, model);
						break;
					case "aktif-pasif":
						await TopluAktifPasif(connection, model);
						break;
					case "sil":
						await TopluSil(connection, model.SecilenStoklar);
						break;
					default:
						return Json(new { success = false, message = "Geçersiz işlem!" });
				}

				return Json(new { success = true, message = "Toplu işlem başarıyla tamamlandı!" });
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Toplu işlem hatası");
				return Json(new { success = false, message = "İşlem sırasında hata oluştu!" });
			}
		}

		[HttpPost]
		public async Task<IActionResult> Delete(int id)
		{
			try
			{
				var stok = await _stokRepository.GetByIdAsync(id);
				if (stok == null)
					return Json(new { success = false, message = "Stok bulunamadı!" });

				// Satış kaydı var mı kontrol et
				using var connection = new SqliteConnection(_connectionString);
				var satisVarMi = await connection.QueryFirstOrDefaultAsync<int>(
					"SELECT COUNT(*) FROM SatisDetay WHERE StokId = @id", new { id });

				if (satisVarMi > 0)
				{
					return Json(new { success = false, message = "Bu stokun satış kayıtları bulunduğu için silinemez!" });
				}

				// Resmi sil
				if (!string.IsNullOrEmpty(stok.StokResmi))
				{
					DeleteImage(stok.StokResmi);
				}

				await _stokRepository.DeleteAsync(id);
				return Json(new { success = true, message = "Stok başarıyla silindi!" });
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Stok silme hatası");
				return Json(new { success = false, message = "Silme işlemi başarısız!" });
			}
		}

		// Yardımcı metodlar
		private async Task<string> GenerateStokKodu()
		{
			using var connection = new SqliteConnection(_connectionString);
			var lastNumber = await connection.QueryFirstOrDefaultAsync<int>(
				"SELECT COALESCE(MAX(CAST(SUBSTR(StokKodu, 4) AS INTEGER)), 0) FROM Stok WHERE StokKodu LIKE 'STK%'");

			return $"STK{(lastNumber + 1):D6}";
		}

		private async Task<string> SaveImageAsync(IFormFile imageFile)
		{
			var uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "stok");
			Directory.CreateDirectory(uploadsFolder);

			var fileName = $"{Guid.NewGuid()}{Path.GetExtension(imageFile.FileName)}";
			var filePath = Path.Combine(uploadsFolder, fileName);

			using var stream = new FileStream(filePath, FileMode.Create);
			await imageFile.CopyToAsync(stream);

			return $"/uploads/stok/{fileName}";
		}

		private void DeleteImage(string imagePath)
		{
			try
			{
				if (!string.IsNullOrEmpty(imagePath))
				{
					var fullPath = Path.Combine(_webHostEnvironment.WebRootPath, imagePath.TrimStart('/'));
					if (System.IO.File.Exists(fullPath))
					{
						System.IO.File.Delete(fullPath);
					}
				}
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Resim silinirken hata: {ImagePath}", imagePath);
			}
		}

		private List<string> GetBirimler()
		{
			return new List<string>
			{
				"Adet", "Kg", "Gram", "Lt", "ml", "Mt", "Cm", "mm",
				"M²", "M³", "Paket", "Kutu", "Koli", "Düzine", "Çift"
			};
		}

		private async Task<dynamic> GetStokStatistics()
		{
			using var connection = new SqliteConnection(_connectionString);

			var stats = await connection.QueryFirstAsync(@"
                SELECT 
                    COUNT(*) as ToplamStok,
                    COUNT(CASE WHEN Aktif = 1 THEN 1 END) as AktifStok,
                    COUNT(CASE WHEN MevcutMiktar <= MinimumStok THEN 1 END) as KritikStok,
                    COUNT(CASE WHEN MevcutMiktar >= MaksimumStok THEN 1 END) as FazlaStok,
                    COALESCE(SUM(CASE WHEN Aktif = 1 THEN MevcutMiktar * SatisFiyati END), 0) as ToplamDeger,
                    COUNT(CASE WHEN StokResmi IS NOT NULL AND StokResmi != '' THEN 1 END) as ResimliStok
                FROM Stok");

			return stats;
		}

		private async Task TopluFiyatGuncelle(SqliteConnection connection, TopluStokViewModel model)
		{
			if (model.FiyatArtisOrani.HasValue)
			{
				// Yüzde artış
				await connection.ExecuteAsync(@"
                    UPDATE Stok 
                    SET AlisFiyati = AlisFiyati * (1 + @oran / 100),
                        SatisFiyati = SatisFiyati * (1 + @oran / 100),
                        GuncellemeTarihi = @tarih
                    WHERE Id IN @ids",
					new { oran = model.FiyatArtisOrani.Value, tarih = DateTime.Now, ids = model.SecilenStoklar });
			}
			else
			{
				// Sabit fiyat
				var updateSql = "UPDATE Stok SET GuncellemeTarihi = @tarih";
				var parameters = new DynamicParameters();
				parameters.Add("tarih", DateTime.Now);
				parameters.Add("ids", model.SecilenStoklar);

				if (model.YeniAlisFiyati.HasValue)
				{
					updateSql += ", AlisFiyati = @alisFiyati";
					parameters.Add("alisFiyati", model.YeniAlisFiyati.Value);
				}

				if (model.YeniSatisFiyati.HasValue)
				{
					updateSql += ", SatisFiyati = @satisFiyati";
					parameters.Add("satisFiyati", model.YeniSatisFiyati.Value);
				}

				updateSql += " WHERE Id IN @ids";
				await connection.ExecuteAsync(updateSql, parameters);
			}
		}

		private async Task TopluKategoriDegistir(SqliteConnection connection, TopluStokViewModel model)
		{
			await connection.ExecuteAsync(@"
                UPDATE Stok 
                SET KategoriId = @kategoriId, GuncellemeTarihi = @tarih
                WHERE Id IN @ids",
				new { kategoriId = model.YeniKategoriId, tarih = DateTime.Now, ids = model.SecilenStoklar });
		}

		private async Task TopluAktifPasif(SqliteConnection connection, TopluStokViewModel model)
		{
			await connection.ExecuteAsync(@"
                UPDATE Stok 
                SET Aktif = @aktif, GuncellemeTarihi = @tarih
                WHERE Id IN @ids",
				new { aktif = model.AktifDurum, tarih = DateTime.Now, ids = model.SecilenStoklar });
		}

		private async Task TopluSil(SqliteConnection connection, List<int> stokIds)
		{
			// Önce satış kayıtlarını kontrol et
			var satisVarMi = await connection.QueryFirstOrDefaultAsync<int>(
				"SELECT COUNT(*) FROM SatisDetay WHERE StokId IN @ids", new { ids = stokIds });

			if (satisVarMi > 0)
			{
				throw new InvalidOperationException("Seçilen stokların satış kayıtları bulunduğu için silinemez!");
			}

			// Resimleri sil
			var resimler = await connection.QueryAsync<string>(
				"SELECT StokResmi FROM Stok WHERE Id IN @ids AND StokResmi IS NOT NULL", new { ids = stokIds });

			foreach (var resim in resimler)
			{
				DeleteImage(resim);
			}

			// Stokları sil
			await connection.ExecuteAsync("DELETE FROM Stok WHERE Id IN @ids", new { ids = stokIds });
		}

		// StokController.cs dosyasına eklenecek metodlar

		[HttpGet]
		public async Task<IActionResult> GetCriticalStock(int count = 10)
		{
			try
			{
				using var connection = new SqliteConnection(_connectionString);

				var criticalStocks = await connection.QueryAsync(@"
            SELECT 
                s.Id,
                s.StokKodu,
                s.StokAdi,
                s.MevcutMiktar,
                s.MinimumStok,
                s.Birimi,
                k.KategoriAdi,
                k.Renk as KategoriRenk,
                CASE 
                    WHEN s.MevcutMiktar = 0 THEN 'Tükendi'
                    WHEN s.MevcutMiktar <= s.MinimumStok THEN 'Kritik'
                    ELSE 'Normal'
                END as StokDurumu
            FROM Stok s
            LEFT JOIN StokKategori k ON s.KategoriId = k.Id
            WHERE s.Aktif = 1 
              AND s.MevcutMiktar <= s.MinimumStok
            ORDER BY 
                CASE WHEN s.MevcutMiktar = 0 THEN 0 ELSE 1 END,
                (s.MevcutMiktar * 1.0 / NULLIF(s.MinimumStok, 0)) ASC
            LIMIT @count", new { count });

				return Json(criticalStocks);
			}
			catch (Exception ex)
			{
				_logger?.LogError(ex, "Kritik stoklar alınırken hata oluştu");
				return Json(new List<object>());
			}
		}

		[HttpGet]
		public async Task<IActionResult> GetStokDurumu()
		{
			try
			{
				using var connection = new SqliteConnection(_connectionString);

				var durum = await connection.QueryFirstAsync(@"
            SELECT 
                COUNT(*) as ToplamStok,
                COUNT(CASE WHEN Aktif = 1 THEN 1 END) as AktifStok,
                COUNT(CASE WHEN MevcutMiktar = 0 THEN 1 END) as TukenenStok,
                COUNT(CASE WHEN MevcutMiktar <= MinimumStok AND MevcutMiktar > 0 THEN 1 END) as KritikStok,
                COUNT(CASE WHEN MevcutMiktar >= MaksimumStok THEN 1 END) as FazlaStok,
                COALESCE(SUM(CASE WHEN Aktif = 1 THEN MevcutMiktar * SatisFiyati END), 0) as ToplamStokDegeri
            FROM Stok 
            WHERE Aktif = 1");

				return Json(durum);
			}
			catch (Exception ex)
			{
				_logger?.LogError(ex, "Stok durumu alınırken hata oluştu");
				return Json(new
				{
					toplamStok = 0,
					aktifStok = 0,
					tukenenStok = 0,
					kritikStok = 0,
					fazlaStok = 0,
					toplamStokDegeri = 0
				});
			}
		}

		[HttpPost]
		public async Task<IActionResult> HizliStokGuncelle([FromBody] HizliStokGuncelleModel model)
		{
			try
			{
				using var connection = new SqliteConnection(_connectionString);

				var stok = await _stokRepository.GetByIdAsync(model.StokId);
				if (stok == null)
					return Json(new { success = false, message = "Stok bulunamadı!" });

				// Mevcut miktarı güncelle
				stok.MevcutMiktar = model.YeniMiktar;
				stok.GuncellemeTarihi = DateTime.Now;

				await _stokRepository.UpdateAsync(stok);

				return Json(new
				{
					success = true,
					message = "Stok miktarı başarıyla güncellendi!",
					yeniMiktar = model.YeniMiktar
				});
			}
			catch (Exception ex)
			{
				//_logger?.LogError(ex, "Hızlı stok güncelleme hatası");
				return Json(new { success = false, message = "Güncelleme sırasında hata oluştu!" });
			}
		}

		public class HizliStokGuncelleModel
		{
			public int StokId { get; set; }
			public int YeniMiktar { get; set; }
			public string Aciklama { get; set; }
		}


	}
}
