using Dapper;
using KTSWeb.Models.Entities;
using KTSWeb.Models.ViewModels;
using KTSWeb.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;

namespace KTSWeb.Controllers
{
	public class AyarController : Controller
	{
		private readonly IAyarService _ayarService;
		private readonly IDovizService _dovizService;
		private readonly ILogger<AyarController> _logger;
		private readonly string _connectionString;

		public AyarController(
			IAyarService ayarService,
			IDovizService dovizService, string connectionString,
			ILogger<AyarController> logger)
		{
			_ayarService = ayarService;
			_dovizService = dovizService;
			_connectionString = connectionString;
			_logger = logger;
		}

		public async Task<IActionResult> Index()
		{
			var model = await _ayarService.GetAyarlarViewModelAsync();
			return View(model);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Index(AyarlarViewModel model)
		{
			if (ModelState.IsValid)
			{
				try
				{
					await _ayarService.SaveAyarlarAsync(model);
					TempData["Success"] = "Ayarlar başarıyla kaydedildi!";
					return RedirectToAction(nameof(Index));
				}
				catch (Exception ex)
				{
					_logger.LogError(ex, "Ayarlar kaydedilirken hata oluştu");
					TempData["Error"] = "Ayarlar kaydedilirken bir hata oluştu!";
				}
			}

			return View(model);
		}

		public async Task<IActionResult> DovizKurlari(int page = 1, string doviz = "")
		{
			var pageSize = await _ayarService.GetAyarAsync<int>("SayfaBasinaKayit", 25);

			using var connection = new SqliteConnection(_connectionString);
			await _ayarService.GetAyarAsync(connection.ConnectionString);

			var whereClause = "WHERE 1=1";
			var parameters = new Dapper.DynamicParameters();

			if (!string.IsNullOrEmpty(doviz))
			{
				whereClause += " AND DovizKodu = @doviz";
				parameters.Add("doviz", doviz);
			}

			var sql = $@"
                SELECT * FROM DovizKuru 
                {whereClause}
                ORDER BY Tarih DESC, DovizKodu
                LIMIT @pageSize OFFSET @offset";

			parameters.Add("pageSize", pageSize);
			parameters.Add("offset", (page - 1) * pageSize);

			var kurlar = await connection.QueryAsync<DovizKuru>(sql, parameters);

			ViewBag.CurrentPage = page;
			ViewBag.SelectedDoviz = doviz;
			ViewBag.PageSize = pageSize;

			return View(kurlar);
		}

		[HttpPost]
		public async Task<IActionResult> YukleVarsayilanAyarlar()
		{
			try
			{
				var sonuc = await _ayarService.LoadDefaultSettingsAsync();
				if (sonuc)
				{
					TempData["Success"] = "Varsayılan ayarlar yüklendi!";
				}
				else
				{
					TempData["Error"] = "Varsayılan ayarlar yüklenirken hata oluştu!";
				}
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Varsayılan ayarlar yüklenirken hata");
				TempData["Error"] = "Bir hata oluştu!";
			}

			return RedirectToAction(nameof(Index));
		}

		[HttpPost]
		public async Task<IActionResult> DovizKurlariniGuncelle()
		{
			try
			{
				var sonuc = await _dovizService.UpdateDovizKurlariAsync();
				if (sonuc)
				{
					TempData["Success"] = "Döviz kurları güncellendi!";
				}
				else
				{
					TempData["Error"] = "Döviz kurları güncellenirken hata oluştu!";
				}
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Döviz kurları güncellenirken hata");
				TempData["Error"] = "Bir hata oluştu!";
			}

			return RedirectToAction(nameof(DovizKurlari));
		}

		[HttpGet]
		public async Task<IActionResult> GetFirmaInfo()
		{
			var firmaInfo = new
			{
				FirmaAdi = await _ayarService.GetAyarAsync("FirmaAdi", "KTS Web"),
				FirmaAdres = await _ayarService.GetAyarAsync("FirmaAdres"),
				FirmaTelefon = await _ayarService.GetAyarAsync("FirmaTelefon"),
				FirmaEmail = await _ayarService.GetAyarAsync("FirmaEmail"),
				Logo = await _ayarService.GetAyarAsync("Logo"),
				VergiNo = await _ayarService.GetAyarAsync("VergiNo"),
				VergiDairesi = await _ayarService.GetAyarAsync("VergiDairesi")
			};

			return Json(firmaInfo);
		}
	}

}
