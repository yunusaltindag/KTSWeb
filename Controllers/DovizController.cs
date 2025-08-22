using KTSWeb.Services;
using Microsoft.AspNetCore.Mvc;

namespace KTSWeb.Controllers
{
	public class DovizController : Controller
	{
		private readonly IDovizService _dovizService;
		private readonly ILogger<DovizController> _logger;

		public DovizController(IDovizService dovizService, ILogger<DovizController> logger)
		{
			_dovizService = dovizService;
			_logger = logger;
		}

		public async Task<IActionResult> Index()
		{
			var kurlar = await _dovizService.GetGuncelKurlarAsync();
			return View(kurlar);
		}

		[HttpPost]
		public async Task<IActionResult> UpdateKurlar()
		{
			try
			{
				var sonuc = await _dovizService.UpdateDovizKurlariAsync();

				if (sonuc)
				{
					TempData["Success"] = "Döviz kurları başarıyla güncellendi!";
				}
				else
				{
					TempData["Error"] = "Döviz kurları güncellenirken hata oluştu!";
				}
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Manuel kur güncelleme hatası");
				TempData["Error"] = "Bir hata oluştu: " + ex.Message;
			}

			return RedirectToAction(nameof(Index));
		}

		[HttpGet]
		public async Task<IActionResult> GetGuncelKurlar()
		{
			var kurlar = await _dovizService.GetGuncelKurlarAsync();
			return Json(kurlar.Select(k => new {
				k.DovizKodu,
				k.DovizAdi,
				k.AlisFiyati,
				k.SatisFiyati,
				Tarih = k.Tarih.ToString("dd.MM.yyyy")
			}));
		}

		[HttpPost]
		public async Task<IActionResult> ConvertCurrency([FromBody] ConvertRequest request)
		{
			try
			{
				decimal sonuc = 0;

				if (request.FromCurrency == "TRY")
				{
					sonuc = await _dovizService.ConvertFromTLAsync(request.Amount, request.ToCurrency);
				}
				else if (request.ToCurrency == "TRY")
				{
					sonuc = await _dovizService.ConvertToTLAsync(request.Amount, request.FromCurrency);
				}
				else
				{
					// Önce TL'ye çevir, sonra hedef dövize
					var tlTutar = await _dovizService.ConvertToTLAsync(request.Amount, request.FromCurrency);
					sonuc = await _dovizService.ConvertFromTLAsync(tlTutar, request.ToCurrency);
				}

				return Json(new { success = true, result = sonuc });
			}
			catch (Exception ex)
			{
				return Json(new { success = false, message = ex.Message });
			}
		}
	}

	public class ConvertRequest
	{
		public decimal Amount { get; set; }
		public string FromCurrency { get; set; }
		public string ToCurrency { get; set; }
	}
}
