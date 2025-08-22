using Dapper;
using KTSWeb.Data;
using KTSWeb.Models.Entities;
using KTSWeb.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;

namespace KTSWeb.Controllers
{
	public class CariController : Controller
	{
		private readonly IRepository<Cari> _cariRepository;
		private readonly IDovizService _dovizService;
		private readonly string _connectionString;

		public CariController(IRepository<Cari> cariRepository, string connectionString, IDovizService dovizService)
		{
			_cariRepository = cariRepository;
			_connectionString = connectionString;
			_dovizService = dovizService;
		}

		public async Task<IActionResult> Index(string search = "", string tip = "", int page = 1)
		{
			using var connection = new SqliteConnection(_connectionString);

			var whereClause = "WHERE 1=1";
			var parameters = new DynamicParameters();

			if (!string.IsNullOrEmpty(search))
			{
				whereClause += " AND (CariAdi LIKE @search OR CariKodu LIKE @search OR VergiNo LIKE @search OR Telefon LIKE @search)";
				parameters.Add("search", $"%{search}%");
			}

			if (!string.IsNullOrEmpty(tip))
			{
				whereClause += " AND CariTipi = @tip";
				parameters.Add("tip", tip);
			}

			var sql = $@"
                SELECT * FROM Cari 
                {whereClause}
                ORDER BY CariAdi
                LIMIT 50 OFFSET @offset";

			parameters.Add("offset", (page - 1) * 50);

			var cariler = await connection.QueryAsync<Cari>(sql, parameters);

			// İstatistikler
			var stats = await GetCariStatistics();

			ViewBag.Search = search;
			ViewBag.Tip = tip;
			ViewBag.Stats = stats;
			ViewBag.Page = page;

			return View(cariler);
		}

		public IActionResult Create()
		{
			return View();
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Create(Cari cari)
		{
			if (ModelState.IsValid)
			{
				// Cari kodu otomatik oluştur
				if (string.IsNullOrEmpty(cari.CariKodu))
				{
					cari.CariKodu = await GenerateCariKodu(cari.CariTipi);
				}

				try
				{
					await _cariRepository.InsertAsync(cari);
					TempData["Success"] = "Cari başarıyla oluşturuldu.";
					return RedirectToAction(nameof(Index));
				}
				catch (Exception)
				{
					TempData["Error"] = "Cari oluşturulurken bir hata oluştu. Cari kodu zaten kullanımda olabilir.";
				}
			}
			return View(cari);
		}

		public async Task<IActionResult> Edit(int id)
		{
			var cari = await _cariRepository.GetByIdAsync(id);
			if (cari == null)
				return NotFound();

			return View(cari);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Edit(int id, Cari cari)
		{
			if (id != cari.Id)
				return NotFound();

			if (ModelState.IsValid)
			{
				try
				{
					await _cariRepository.UpdateAsync(cari);
					TempData["Success"] = "Cari başarıyla güncellendi.";
					return RedirectToAction(nameof(Index));
				}
				catch (Exception)
				{
					TempData["Error"] = "Cari güncellenirken bir hata oluştu.";
				}
			}
			return View(cari);
		}

		[HttpPost]
		public async Task<IActionResult> Delete(int id)
		{
			try
			{
				// Önce carinin satış kaydı olup olmadığını kontrol et
				using var connection = new SqliteConnection(_connectionString);
				var satisVarMi = await connection.QueryFirstOrDefaultAsync<int>(
					"SELECT COUNT(*) FROM Satis WHERE CariId = @id", new { id });

				if (satisVarMi > 0)
				{
					return Json(new { success = false, message = "Bu carinin satış kayıtları bulunduğu için silinemez!" });
				}

				await _cariRepository.DeleteAsync(id);
				return Json(new { success = true, message = "Cari başarıyla silindi!" });
			}
			catch (Exception)
			{
				return Json(new { success = false, message = "Silme işlemi başarısız!" });
			}
		}

		public async Task<IActionResult> Details(int id)
		{
			using var connection = new SqliteConnection(_connectionString);

			var cari = await _cariRepository.GetByIdAsync(id);
			if (cari == null)
				return NotFound();

			// Cari hareketleri
			var hareketler = await connection.QueryAsync(@"
                SELECT 
                    'Satış' as IslemTipi,
                    SatisNo as BelgeNo,
                    SatisTarihi as Tarih,
                    GenelToplam as Tutar,
                    OdenenTutar,
                    KalanTutar,
                    Aciklama
                FROM Satis 
                WHERE CariId = @id
                ORDER BY SatisTarihi DESC
                LIMIT 20", new { id });

			ViewBag.Hareketler = hareketler;
			return View(cari);
		}

		[HttpGet]
		public async Task<IActionResult> SearchCari(string term)
		{
			using var connection = new SqliteConnection(_connectionString);

			var cariler = await connection.QueryAsync<object>(@"
                SELECT Id, CariKodu, CariAdi, CariTipi, Telefon, Bakiye 
                FROM Cari 
                WHERE Aktif = 1 
                  AND (CariAdi LIKE @term OR CariKodu LIKE @term)
                ORDER BY CariAdi
                LIMIT 10", new { term = $"%{term}%" });

			return Json(cariler);
		}

		[HttpPost]
		public async Task<IActionResult> UpdateBakiye(int id, decimal yeniBakiye, string aciklama)
		{
			try
			{
				using var connection = new SqliteConnection(_connectionString);

				await connection.ExecuteAsync(@"
                    UPDATE Cari SET Bakiye = @yeniBakiye WHERE Id = @id",
					new { yeniBakiye, id });

				// Kasa hareketi kaydet
				await connection.ExecuteAsync(@"
                    INSERT INTO Kasa (Tarih, IslemTipi, Aciklama, Tutar, CariId)
                    VALUES (@tarih, @islemTipi, @aciklama, @tutar, @cariId)",
					new
					{
						tarih = DateTime.Now,
						islemTipi = yeniBakiye > 0 ? "Gelir" : "Gider",
						aciklama = aciklama ?? "Cari bakiye güncellendi",
						tutar = Math.Abs(yeniBakiye),
						cariId = id
					});

				return Json(new { success = true, message = "Bakiye başarıyla güncellendi!" });
			}
			catch (Exception)
			{
				return Json(new { success = false, message = "Bakiye güncellenirken hata oluştu!" });
			}
		}

		private async Task<string> GenerateCariKodu(string cariTipi)
		{
			using var connection = new SqliteConnection(_connectionString);

			var prefix = cariTipi switch
			{
				"Müşteri" => "MUS",
				"Tedarikçi" => "TED",
				_ => "CAR"
			};

			var lastNumber = await connection.QueryFirstOrDefaultAsync<int>(@"
                SELECT COALESCE(MAX(CAST(SUBSTR(CariKodu, 4) AS INTEGER)), 0) 
                FROM Cari 
                WHERE CariKodu LIKE @prefix", new { prefix = prefix + "%" });

			return $"{prefix}{(lastNumber + 1):D6}";
		}

		private async Task<dynamic> GetCariStatistics()
		{
			using var connection = new SqliteConnection(_connectionString);

			var stats = await connection.QueryFirstAsync(@"
                SELECT 
                    COUNT(*) as ToplamCari,
                    COUNT(CASE WHEN CariTipi = 'Müşteri' THEN 1 END) as MusteriSayisi,
                    COUNT(CASE WHEN CariTipi = 'Tedarikçi' THEN 1 END) as TedarikciSayisi,
                    COUNT(CASE WHEN Aktif = 1 THEN 1 END) as AktifCari,
                    COALESCE(SUM(CASE WHEN Bakiye > 0 THEN Bakiye END), 0) as ToplamAlacak,
                    COALESCE(SUM(CASE WHEN Bakiye < 0 THEN ABS(Bakiye) END), 0) as ToplamBorc
                FROM Cari");

			return stats;
		}
	}
}