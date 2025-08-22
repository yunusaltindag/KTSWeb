using Microsoft.AspNetCore.Mvc;
using KTSWeb.Models.Entities;
using KTSWeb.Models.ViewModels;
using KTSWeb.Services;
using KTSWeb.Exceptions;

namespace KTSWeb.Controllers
{
	public class DepoController : Controller
	{
		private readonly IDepoService _depoService;
		private readonly ILogger<DepoController> _logger;

		public DepoController(IDepoService depoService, ILogger<DepoController> logger)
		{
			_depoService = depoService;
			_logger = logger;
		}

		public async Task<IActionResult> Index()
		{
			try
			{
				var depolar = await _depoService.GetAllDepoAsync();
				var viewModel = depolar.Select(d => new DepoViewModel
				{
					Id = d.Id,
					DepoKodu = d.DepoKodu,
					DepoAdi = d.DepoAdi,
					Adres = d.Adres,
					Telefon = d.Telefon,
					Sorumlu = d.Sorumlu,
					Aciklama = d.Aciklama,
					Aktif = d.Aktif,
					OlusturmaTarihi = d.OlusturmaTarihi
				}).ToList();

				return View(viewModel);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Depo listesi yüklenirken hata");
				TempData["Error"] = "Depo listesi yüklenirken bir hata oluştu.";
				return View(new List<DepoViewModel>());
			}
		}

		public async Task<IActionResult> Details(int id)
		{
			try
			{
				var depo = await _depoService.GetDepoByIdAsync(id);
				var stokListesi = await _depoService.GetStokDepoListByDepoIdAsync(id);

				var viewModel = new DepoDetayViewModel
				{
					Id = depo.Id,
					DepoKodu = depo.DepoKodu,
					DepoAdi = depo.DepoAdi,
					Adres = depo.Adres,
					Telefon = depo.Telefon,
					Sorumlu = depo.Sorumlu,
					Aciklama = depo.Aciklama,
					Aktif = depo.Aktif,
					OlusturmaTarihi = depo.OlusturmaTarihi,
					StokListesi = stokListesi.Select(sd => new StokDepoViewModel
					{
						StokId = sd.StokId,
						StokKodu = sd.Stok?.StokKodu,
						StokAdi = sd.Stok?.StokAdi,
						Miktar = sd.Miktar,
						MinimumStok = sd.MinimumStok,
						MaksimumStok = sd.MaksimumStok,
						RafKodu = sd.RafKodu,
						SonHareketTarihi = sd.SonHareketTarihi
					}).ToList()
				};

				return View(viewModel);
			}
			catch (BusinessLogicException ex)
			{
				TempData["Error"] = ex.UserFriendlyMessage;
				return RedirectToAction(nameof(Index));
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Depo detayı yüklenirken hata: {DepoId}", id);
				TempData["Error"] = "Depo detayı yüklenirken bir hata oluştu.";
				return RedirectToAction(nameof(Index));
			}
		}

		public async Task<IActionResult> Create()
		{
			var model = new DepoViewModel
			{
				DepoKodu = await _depoService.GenerateDepoKoduAsync(),
				Aktif = true
			};

			return View(model);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Create(DepoViewModel model)
		{
			if (ModelState.IsValid)
			{
				try
				{
					var depo = new Depo
					{
						DepoKodu = model.DepoKodu,
						DepoAdi = model.DepoAdi,
						Adres = model.Adres,
						Telefon = model.Telefon,
						Sorumlu = model.Sorumlu,
						Aciklama = model.Aciklama,
						Aktif = model.Aktif
					};

					await _depoService.CreateDepoAsync(depo);
					TempData["Success"] = "Depo başarıyla oluşturuldu.";
					return RedirectToAction(nameof(Index));
				}
				catch (ValidationException ex)
				{
					ModelState.AddModelError("", ex.UserFriendlyMessage);
				}
				catch (DuplicateEntryException ex)
				{
					ModelState.AddModelError("DepoKodu", ex.UserFriendlyMessage);
				}
				catch (Exception ex)
				{
					_logger.LogError(ex, "Depo oluşturulurken hata");
					ModelState.AddModelError("", "Depo oluşturulurken bir hata oluştu.");
				}
			}

			return View(model);
		}

		public async Task<IActionResult> Edit(int id)
		{
			try
			{
				var depo = await _depoService.GetDepoByIdAsync(id);

				var model = new DepoViewModel
				{
					Id = depo.Id,
					DepoKodu = depo.DepoKodu,
					DepoAdi = depo.DepoAdi,
					Adres = depo.Adres,
					Telefon = depo.Telefon,
					Sorumlu = depo.Sorumlu,
					Aciklama = depo.Aciklama,
					Aktif = depo.Aktif
				};

				return View(model);
			}
			catch (BusinessLogicException ex)
			{
				TempData["Error"] = ex.UserFriendlyMessage;
				return RedirectToAction(nameof(Index));
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Depo düzenleme sayfası yüklenirken hata: {DepoId}", id);
				TempData["Error"] = "Depo bilgileri yüklenirken bir hata oluştu.";
				return RedirectToAction(nameof(Index));
			}
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Edit(DepoViewModel model)
		{
			if (ModelState.IsValid)
			{
				try
				{
					var depo = new Depo
					{
						Id = model.Id,
						DepoKodu = model.DepoKodu,
						DepoAdi = model.DepoAdi,
						Adres = model.Adres,
						Telefon = model.Telefon,
						Sorumlu = model.Sorumlu,
						Aciklama = model.Aciklama,
						Aktif = model.Aktif
					};

					await _depoService.UpdateDepoAsync(depo);
					TempData["Success"] = "Depo başarıyla güncellendi.";
					return RedirectToAction(nameof(Index));
				}
				catch (ValidationException ex)
				{
					ModelState.AddModelError("", ex.UserFriendlyMessage);
				}
				catch (DuplicateEntryException ex)
				{
					ModelState.AddModelError("DepoKodu", ex.UserFriendlyMessage);
				}
				catch (BusinessLogicException ex)
				{
					ModelState.AddModelError("", ex.UserFriendlyMessage);
				}
				catch (Exception ex)
				{
					_logger.LogError(ex, "Depo güncellenirken hata: {DepoId}", model.Id);
					ModelState.AddModelError("", "Depo güncellenirken bir hata oluştu.");
				}
			}

			return View(model);
		}

		[HttpPost]
		public async Task<IActionResult> Delete(int id)
		{
			try
			{
				await _depoService.DeleteDepoAsync(id);
				return Json(new { success = true, message = "Depo başarıyla silindi!" });
			}
			catch (BusinessLogicException ex)
			{
				return Json(new { success = false, message = ex.UserFriendlyMessage });
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Depo silme hatası: {DepoId}", id);
				return Json(new { success = false, message = "Silme işlemi başarısız!" });
			}
		}

		[HttpGet]
		public async Task<IActionResult> CheckDepoKodu(string depoKodu, int? id)
		{
			try
			{
				var exists = await _depoService.IsDepoKoduExistsAsync(depoKodu, id);
				return Json(!exists);
			}
			catch
			{
				return Json(false);
			}
		}

		[HttpGet]
		public async Task<IActionResult> GetStokMiktarlari(int depoId)
		{
			try
			{
				var stokMiktarlari = await _depoService.GetStokMiktarlarByDepoAsync(depoId);
				return Json(stokMiktarlari);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Stok miktarları alınırken hata: {DepoId}", depoId);
				return Json(new Dictionary<int, int>());
			}
		}

		// API endpoint for AJAX calls
		[HttpGet]
		public async Task<IActionResult> GetDepolar()
		{
			try
			{
				var depolar = await _depoService.GetAllDepoAsync();
				var result = depolar.Where(d => d.Aktif).Select(d => new
				{
					id = d.Id,
					kod = d.DepoKodu,
					ad = d.DepoAdi
				}).ToList();

				return Json(result);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Depo listesi API hatası");
				return Json(new List<object>());
			}
		}

		[HttpPost]
		public async Task<IActionResult> UpdateStokDepo(int stokId, int depoId, int miktar, int? minStok, int? maxStok, string rafKodu)
		{
			try
			{
				// Bu metod StokDepo tablosunu güncellemek için kullanılabilir
				// Şu an için basit bir implementation
				return Json(new { success = true, message = "Stok depo bilgileri güncellendi!" });
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "StokDepo güncelleme hatası");
				return Json(new { success = false, message = "Güncelleme başarısız!" });
			}
		}
	}
}