using Dapper;
using KTSWeb.Data;
using KTSWeb.Models.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;

namespace KTSWeb.Controllers
{
	public class StokKategoriController : Controller
	{
		private readonly IRepository<StokKategori> _kategoriRepository;
		private readonly string _connectionString;
		private readonly ILogger<StokKategoriController> _logger;

		public StokKategoriController(
			IRepository<StokKategori> kategoriRepository,
			string connectionString,
			ILogger<StokKategoriController> logger)
		{
			_kategoriRepository = kategoriRepository;
			_connectionString = connectionString;
			_logger = logger;
		}

		public async Task<IActionResult> Index()
		{
			using var connection = new SqliteConnection(_connectionString);

			var kategoriler = await connection.QueryAsync(@"
                SELECT 
                    k.*,
                    uk.KategoriAdi as UstKategoriAdi,
                    COUNT(s.Id) as StokSayisi
                FROM StokKategori k
                LEFT JOIN StokKategori uk ON k.UstKategoriId = uk.Id
                LEFT JOIN Stok s ON k.Id = s.KategoriId
                WHERE k.Aktif = 1
                GROUP BY k.Id
                ORDER BY k.KategoriAdi");

			return View(kategoriler);
		}

		public async Task<IActionResult> Create()
		{
			ViewBag.UstKategoriler = await GetUstKategoriler();
			ViewBag.Ikonlar = GetBootstrapIcons();
			ViewBag.Renkler = GetRenkPaleti();
			return View();
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Create(StokKategori kategori)
		{
			if (ModelState.IsValid)
			{
				try
				{
					kategori.KategoriKodu = await GenerateKategoriKodu();
					await _kategoriRepository.InsertAsync(kategori);
					TempData["Success"] = "Kategori başarıyla oluşturuldu.";
					return RedirectToAction(nameof(Index));
				}
				catch (Exception ex)
				{
					_logger.LogError(ex, "Kategori oluşturulurken hata");
					TempData["Error"] = "Kategori oluşturulurken bir hata oluştu.";
				}
			}

			ViewBag.UstKategoriler = await GetUstKategoriler();
			ViewBag.Ikonlar = GetBootstrapIcons();
			ViewBag.Renkler = GetRenkPaleti();
			return View(kategori);
		}

		public async Task<IActionResult> Edit(int id)
		{
			var kategori = await _kategoriRepository.GetByIdAsync(id);
			if (kategori == null)
				return NotFound();

			ViewBag.UstKategoriler = await GetUstKategoriler(id);
			ViewBag.Ikonlar = GetBootstrapIcons();
			ViewBag.Renkler = GetRenkPaleti();
			return View(kategori);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Edit(StokKategori kategori)
		{
			if (ModelState.IsValid)
			{
				try
				{
					await _kategoriRepository.UpdateAsync(kategori);
					TempData["Success"] = "Kategori başarıyla güncellendi.";
					return RedirectToAction(nameof(Index));
				}
				catch (Exception ex)
				{
					_logger.LogError(ex, "Kategori güncellenirken hata");
					TempData["Error"] = "Kategori güncellenirken bir hata oluştu.";
				}
			}

			ViewBag.UstKategoriler = await GetUstKategoriler(kategori.Id);
			ViewBag.Ikonlar = GetBootstrapIcons();
			ViewBag.Renkler = GetRenkPaleti();
			return View(kategori);
		}

		[HttpPost]
		public async Task<IActionResult> Delete(int id)
		{
			try
			{
				// Alt kategoriler var mı kontrol et
				using var connection = new SqliteConnection(_connectionString);
				var altKategoriSayisi = await connection.QueryFirstOrDefaultAsync<int>(
					"SELECT COUNT(*) FROM StokKategori WHERE UstKategoriId = @id", new { id });

				if (altKategoriSayisi > 0)
				{
					return Json(new { success = false, message = "Bu kategorinin alt kategorileri bulunduğu için silinemez!" });
				}

				// Stok kayıtları var mı kontrol et
				var stokSayisi = await connection.QueryFirstOrDefaultAsync<int>(
					"SELECT COUNT(*) FROM Stok WHERE KategoriId = @id", new { id });

				if (stokSayisi > 0)
				{
					return Json(new { success = false, message = "Bu kategoride stok kayıtları bulunduğu için silinemez!" });
				}

				await _kategoriRepository.DeleteAsync(id);
				return Json(new { success = true, message = "Kategori başarıyla silindi!" });
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Kategori silme hatası");
				return Json(new { success = false, message = "Silme işlemi başarısız!" });
			}
		}

		[HttpGet]
		public async Task<IActionResult> GetKategoriler()
		{
			var kategoriler = await _kategoriRepository.GetAllAsync();
			return Json(kategoriler.Where(k => k.Aktif).Select(k => new
			{
				k.Id,
				k.KategoriAdi,
				k.Renk,
				k.Ikon
			}));
		}

		private async Task<string> GenerateKategoriKodu()
		{
			using var connection = new SqliteConnection(_connectionString);
			var lastNumber = await connection.QueryFirstOrDefaultAsync<int>(
				"SELECT COALESCE(MAX(CAST(SUBSTR(KategoriKodu, 4) AS INTEGER)), 0) FROM StokKategori WHERE KategoriKodu LIKE 'KAT%'");

			return $"KAT{(lastNumber + 1):D3}";
		}

		private async Task<IEnumerable<StokKategori>> GetUstKategoriler(int? excludeId = null)
		{
			using var connection = new SqliteConnection(_connectionString);
			var whereClause = "WHERE Aktif = 1 AND UstKategoriId IS NULL";

			if (excludeId.HasValue)
			{
				whereClause += " AND Id != @excludeId";
			}

			return await connection.QueryAsync<StokKategori>(
				$"SELECT * FROM StokKategori {whereClause} ORDER BY KategoriAdi",
				new { excludeId });
		}

		private List<string> GetBootstrapIcons()
		{
			return new List<string>
			{
				"bi-box", "bi-boxes", "bi-archive", "bi-bag", "bi-basket",
				"bi-cart", "bi-shop", "bi-house", "bi-gear", "bi-tools",
				"bi-cpu", "bi-display", "bi-phone", "bi-laptop", "bi-camera",
				"bi-book", "bi-pen", "bi-brush", "bi-paint-bucket", "bi-palette",
				"bi-music-note", "bi-headphones", "bi-mic", "bi-speaker",
				"bi-heart", "bi-star", "bi-gem", "bi-award", "bi-trophy",
				"bi-gift", "bi-balloon", "bi-cake", "bi-cup", "bi-wine",
				"bi-egg", "bi-apple", "bi-basket2", "bi-flower1", "bi-tree"
			};
		}

		private List<object> GetRenkPaleti()
		{
			return new List<object>
			{
				new { kod = "#3B82F6", ad = "Mavi" },
				new { kod = "#EF4444", ad = "Kırmızı" },
				new { kod = "#10B981", ad = "Yeşil" },
				new { kod = "#F59E0B", ad = "Turuncu" },
				new { kod = "#8B5CF6", ad = "Mor" },
				new { kod = "#EC4899", ad = "Pembe" },
				new { kod = "#06B6D4", ad = "Cyan" },
				new { kod = "#84CC16", ad = "Lime" },
				new { kod = "#F97316", ad = "Portakal" },
				new { kod = "#6366F1", ad = "Indigo" },
				new { kod = "#14B8A6", ad = "Teal" },
				new { kod = "#64748B", ad = "Gri" }
			};
		}
	}

}
