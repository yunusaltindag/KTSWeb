using Dapper;
using KTSWeb.Constants;
using KTSWeb.Data;
using KTSWeb.Models.Entities;
using KTSWeb.Models.ViewModels;
using KTSWeb.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using StokFisiSabitleri = KTSWeb.Models.Entities.StokFisiSabitleri;

namespace KTSWeb.Controllers
{
	public class StokFisleriController : Controller
	{
		private readonly IStokFisiService _stokFisiService;
		private readonly IRepository<Stok> _stokRepository;
		private readonly IRepository<Cari> _cariRepository;
		private readonly IRepository<Depo> _depoRepository;
		private readonly string _connectionString;
		private readonly ILogger<StokFisleriController> _logger;

		public StokFisleriController(
			IStokFisiService stokFisiService,
			IRepository<Stok> stokRepository,
			IRepository<Cari> cariRepository,
			IRepository<Depo> depoRepository,
			string connectionString,
			ILogger<StokFisleriController> logger)
		{
			_stokFisiService = stokFisiService;
			_stokRepository = stokRepository;
			_cariRepository = cariRepository;
			_depoRepository = depoRepository;
			_connectionString = connectionString;
			_logger = logger;
		}

		#region Ana Sayfa ve Listeleme

		public async Task<IActionResult> Index(DateTime? baslangic, DateTime? bitis, string? fisTuru, int? depoId, int page = 1)
		{
			try
			{
				var depolar = await _stokFisiService.GetDepolarAsync();
				var stokFisleri = await _stokFisiService.GetStokFisleriAsync(baslangic, bitis, fisTuru, depoId);

				ViewBag.Depolar = depolar;
				ViewBag.FisTurleri = StokFisiSabitleri.FisTurleri;
				ViewBag.Baslangic = baslangic?.ToString("yyyy-MM-dd");
				ViewBag.Bitis = bitis?.ToString("yyyy-MM-dd");
				ViewBag.SelectedFisTuru = fisTuru;
				ViewBag.SelectedDepoId = depoId;

				return View(stokFisleri);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Stok fişleri listesi yüklenirken hata");
				TempData["Error"] = "Stok fişleri yüklenirken bir hata oluştu.";
				return View(new List<StokFisi>());
			}
		}

		public async Task<IActionResult> Details(int id)
		{
			try
			{
				var stokFisi = await _stokFisiService.GetStokFisiViewModelByIdAsync(id);
				if (stokFisi == null)
				{
					TempData["Error"] = "Stok fişi bulunamadı.";
					return RedirectToAction(nameof(Index));
				}

				return View(stokFisi);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Stok fişi detayı yüklenirken hata: {Id}", id);
				TempData["Error"] = "Stok fişi detayı yüklenirken bir hata oluştu.";
				return RedirectToAction(nameof(Index));
			}
		}

		#endregion

		#region Stok Giriş Fişi

		[HttpGet]
		public async Task<IActionResult> StokGiris()
		{
			try
			{
				var model = new StokFisiViewModel
				{
					FisTuru = "Giriş",
					FisTarihi = DateTime.Now,
					FisNo = await _stokFisiService.GenerateFisNoAsync("Giriş"),
					ParaBirimi = "TRY"
				};

				await LoadViewBagDataAsync();
				return View(model);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Stok giriş fişi sayfası yüklenirken hata");
				TempData["Error"] = "Sayfa yüklenirken bir hata oluştu.";
				return RedirectToAction(nameof(Index));
			}
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> StokGiris(StokFisiViewModel model)
		{
			if (!ModelState.IsValid)
			{
				await LoadViewBagDataAsync();
				return View(model);
			}

			try
			{
				var result = await _stokFisiService.CreateStokGirisFisiAsync(model);
				if (result.Success)
				{
					TempData["Success"] = "Stok giriş fişi başarıyla oluşturuldu.";
					return RedirectToAction(nameof(Details), new { id = result.Data });
				}

				TempData["Error"] = result.Message;
				await LoadViewBagDataAsync();
				return View(model);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Stok giriş fişi kaydedilirken hata");
				TempData["Error"] = "Fiş kaydedilirken bir hata oluştu.";
				await LoadViewBagDataAsync();
				return View(model);
			}
		}

		#endregion

		#region Stok Çıkış Fişi

		[HttpGet]
		public async Task<IActionResult> StokCikis()
		{
			try
			{
				var model = new StokFisiViewModel
				{
					FisTuru = "Çıkış",
					FisTarihi = DateTime.Now,
					FisNo = await _stokFisiService.GenerateFisNoAsync("Çıkış"),
					ParaBirimi = "TRY"
				};

				await LoadViewBagDataAsync();
				return View(model);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Stok çıkış fişi sayfası yüklenirken hata");
				TempData["Error"] = "Sayfa yüklenirken bir hata oluştu.";
				return RedirectToAction(nameof(Index));
			}
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> StokCikis(StokFisiViewModel model)
		{
			if (!ModelState.IsValid)
			{
				await LoadViewBagDataAsync();
				return View(model);
			}

			try
			{
				var result = await _stokFisiService.CreateStokCikisFisiAsync(model);
				if (result.Success)
				{
					TempData["Success"] = "Stok çıkış fişi başarıyla oluşturuldu.";
					return RedirectToAction(nameof(Details), new { id = result.Data });
				}

				TempData["Error"] = result.Message;
				await LoadViewBagDataAsync();
				return View(model);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Stok çıkış fişi kaydedilirken hata");
				TempData["Error"] = "Fiş kaydedilirken bir hata oluştu.";
				await LoadViewBagDataAsync();
				return View(model);
			}
		}

		#endregion

		#region Stok Transfer Fişi

		[HttpGet]
		public async Task<IActionResult> StokTransfer()
		{
			try
			{
				var model = new StokTransferViewModel
				{
					FisTuru = "Transfer",
					FisTarihi = DateTime.Now,
					FisNo = await _stokFisiService.GenerateFisNoAsync("Transfer")
				};

				await LoadTransferViewBagDataAsync();
				return View(model);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Stok transfer fişi sayfası yüklenirken hata");
				TempData["Error"] = "Sayfa yüklenirken bir hata oluştu.";
				return RedirectToAction(nameof(Index));
			}
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> StokTransfer(StokTransferViewModel model)
		{
			if (!ModelState.IsValid)
			{
				await LoadTransferViewBagDataAsync();
				return View(model);
			}

			try
			{
				var result = await _stokFisiService.CreateStokTransferFisiAsync(model);
				if (result.Success)
				{
					TempData["Success"] = "Stok transfer fişi başarıyla oluşturuldu.";
					return RedirectToAction(nameof(Details), new { id = result.Data });
				}

				TempData["Error"] = result.Message;
				await LoadTransferViewBagDataAsync();
				return View(model);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Stok transfer fişi kaydedilirken hata");
				TempData["Error"] = "Fiş kaydedilirken bir hata oluştu.";
				await LoadTransferViewBagDataAsync();
				return View(model);
			}
		}

		#endregion

		#region Stok Sayım Fişi

		[HttpGet]
		public async Task<IActionResult> StokSayim()
		{
			try
			{
				var model = new StokSayimViewModel
				{
					FisTuru = "Sayım",
					FisTarihi = DateTime.Now,
					FisNo = await _stokFisiService.GenerateFisNoAsync("Sayım")
				};

				await LoadViewBagDataAsync();
				return View(model);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Stok sayım fişi sayfası yüklenirken hata");
				TempData["Error"] = "Sayfa yüklenirken bir hata oluştu.";
				return RedirectToAction(nameof(Index));
			}
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> StokSayim(StokSayimViewModel model)
		{
			if (!ModelState.IsValid)
			{
				await LoadViewBagDataAsync();
				return View(model);
			}

			try
			{
				var result = await _stokFisiService.CreateStokSayimFisiAsync(model);
				if (result.Success)
				{
					TempData["Success"] = "Stok sayım fişi başarıyla oluşturuldu.";
					return RedirectToAction(nameof(Details), new { id = result.Data });
				}

				TempData["Error"] = result.Message;
				await LoadViewBagDataAsync();
				return View(model);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Stok sayım fişi kaydedilirken hata");
				TempData["Error"] = "Fiş kaydedilirken bir hata oluştu.";
				await LoadViewBagDataAsync();
				return View(model);
			}
		}

		#endregion

		#region Fiş İşlemleri

		[HttpPost]
		public async Task<IActionResult> OnaylaFis(int id)
		{
			try
			{
				var userId = HttpContext.Session.GetInt32("UserId") ?? 0;
				var result = await _stokFisiService.OnaylaFisAsync(id, userId);

				if (result.Success)
				{
					TempData["Success"] = "Fiş başarıyla onaylandı.";
				}
				else
				{
					TempData["Error"] = result.Message;
				}

				return RedirectToAction(nameof(Details), new { id });
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Fiş onaylanırken hata: {Id}", id);
				TempData["Error"] = "Fiş onaylanırken bir hata oluştu.";
				return RedirectToAction(nameof(Details), new { id });
			}
		}

		[HttpPost]
		public async Task<IActionResult> IptalEtFis(int id)
		{
			try
			{
				var result = await _stokFisiService.IptalEtFisAsync(id);

				if (result.Success)
				{
					TempData["Success"] = "Fiş başarıyla iptal edildi.";
				}
				else
				{
					TempData["Error"] = result.Message;
				}

				return RedirectToAction(nameof(Details), new { id });
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Fiş iptal edilirken hata: {Id}", id);
				TempData["Error"] = "Fiş iptal edilirken bir hata oluştu.";
				return RedirectToAction(nameof(Details), new { id });
			}
		}

		[HttpPost]
		public async Task<IActionResult> Delete(int id)
		{
			try
			{
				var result = await _stokFisiService.DeleteFisAsync(id);

				if (result.Success)
				{
					TempData["Success"] = "Fiş başarıyla silindi.";
					return RedirectToAction(nameof(Index));
				}

				TempData["Error"] = result.Message;
				return RedirectToAction(nameof(Details), new { id });
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Fiş silinirken hata: {Id}", id);
				TempData["Error"] = "Fiş silinirken bir hata oluştu.";
				return RedirectToAction(nameof(Details), new { id });
			}
		}

		#endregion

		#region AJAX Methods

		[HttpGet]
		public async Task<IActionResult> GetStokInfo(int stokId, int depoId)
		{
			try
			{
				var stokInfo = await _stokFisiService.GetStokDepoInfoAsync(stokId, depoId);
				return Json(new { success = true, data = stokInfo });
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Stok bilgisi alınırken hata: StokId={StokId}, DepoId={DepoId}", stokId, depoId);
				return Json(new { success = false, message = "Stok bilgisi alınırken hata oluştu." });
			}
		}

		[HttpGet]
		public async Task<IActionResult> SearchStok(string term, int depoId)
		{
			try
			{
				var stoklar = await _stokFisiService.SearchStokByDepoAsync(term, depoId);
				return Json(stoklar);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Stok arama hatası: Term={Term}, DepoId={DepoId}", term, depoId);
				return Json(new List<object>());
			}
		}

		#endregion

		#region Helper Methods

		private async Task LoadViewBagDataAsync()
		{
			ViewBag.Depolar = await _depoRepository.GetAllAsync(d => d.Aktif);
			ViewBag.Cariler = await _cariRepository.GetAllAsync(c => c.Aktif);
		}

		private async Task LoadTransferViewBagDataAsync()
		{
			var depolar = await _depoRepository.GetAllAsync(d => d.Aktif);
			ViewBag.Depolar = depolar;
			ViewBag.KaynakDepolar = depolar;
			ViewBag.HedefDepolar = depolar;
		}

		#endregion
	}
}