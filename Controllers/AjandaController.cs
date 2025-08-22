using Microsoft.AspNetCore.Mvc;
using KTSWeb.Models.Entities;
using KTSWeb.Models.ViewModels;
using KTSWeb.Services;
using KTSWeb.Exceptions;

namespace KTSWeb.Controllers
{
	public class AjandaController : Controller
	{
		private readonly IAjandaService _ajandaService;
		private readonly ILogger<AjandaController> _logger;

		public AjandaController(IAjandaService ajandaService, ILogger<AjandaController> logger)
		{
			_ajandaService = ajandaService;
			_logger = logger;
		}

		public async Task<IActionResult> Index(string? tur = null, string? durum = null, DateTime? baslangic = null, DateTime? bitis = null, string? search = null)
		{
			try
			{
				// Varsayılan tarih aralığı (bu ay)
				if (!baslangic.HasValue)
					baslangic = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
				if (!bitis.HasValue)
					bitis = baslangic.Value.AddMonths(1).AddDays(-1);

				var ajandaList = await _ajandaService.GetAjandaAsync(baslangic, bitis, durum);

				// Filtreleme
				if (!string.IsNullOrEmpty(tur))
					ajandaList = ajandaList.Where(a => a.Turu == tur);

				if (!string.IsNullOrEmpty(search))
					ajandaList = ajandaList.Where(a =>
						a.Baslik.Contains(search, StringComparison.OrdinalIgnoreCase) ||
						(a.Aciklama?.Contains(search, StringComparison.OrdinalIgnoreCase) == true));

				var viewModel = ajandaList.Select(a => new AjandaListViewModel
				{
					Id = a.Id,
					Baslik = a.Baslik,
					Aciklama = a.Aciklama,
					BaslangicTarihi = a.BaslangicTarihi,
					BitisTarihi = a.BitisTarihi,
					TamGunMu = a.TamGunMu,
					Turu = a.Turu,
					Durumu = a.Durumu,
					Onceligi = a.Onceligi,
					Konum = a.Konum,
					Renk = a.Renk,
					TamamlanmaYuzdesi = a.TamamlanmaYuzdesi,
					HatirlaticiVarMi = a.HatirlaticiVarMi
				}).ToList();

				// ViewBag
				ViewBag.Turler = AjandaSabitleri.Turler;
				ViewBag.Durumlar = AjandaSabitleri.Durumlar;
				ViewBag.SelectedTur = tur;
				ViewBag.SelectedDurum = durum;
				ViewBag.BaslangicTarihi = baslangic?.ToString("yyyy-MM-dd");
				ViewBag.BitisTarihi = bitis?.ToString("yyyy-MM-dd");
				ViewBag.Search = search;

				return View(viewModel);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Ajanda listesi yüklenirken hata");
				TempData["Error"] = "Ajanda listesi yüklenirken bir hata oluştu.";
				return View(new List<AjandaListViewModel>());
			}
		}

		public async Task<IActionResult> Calendar(DateTime? month = null)
		{
			try
			{
				var targetMonth = month ?? DateTime.Now;
				var events = await _ajandaService.GetCalendarEventsAsync(targetMonth);

				var calendarEvents = events.Cast<dynamic>().Select(e => new CalendarEventViewModel
				{
					Id = (int)e.Id,
					Title = (string)e.title,
					Start = (DateTime)e.start,
					End = e.end != null ? (DateTime?)e.end : null,
					AllDay = (bool)e.allDay,
					Color = (string)e.color,
					Type = (string)e.type,
					Status = (string)e.status,
					Description = (string)e.description,
					Location = (string)e.location
				}).ToList();

				ViewBag.CurrentMonth = targetMonth;
				ViewBag.EventsJson = System.Text.Json.JsonSerializer.Serialize(calendarEvents);

				return View(calendarEvents);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Takvim görünümü yüklenirken hata");
				TempData["Error"] = "Takvim yüklenirken bir hata oluştu.";
				return View(new List<CalendarEventViewModel>());
			}
		}

		public async Task<IActionResult> Dashboard()
		{
			try
			{
				var dashboardData = await _ajandaService.GetDashboardStatsAsync();
				var bugunkuEtkinlikler = await _ajandaService.GetDailyEventsAsync(DateTime.Today);
				var yaklasanEtkinlikler = await _ajandaService.GetUpcomingEventsAsync(7);
				var aktifGorevler = await _ajandaService.GetActiveTasksAsync();

				var dashboard = new AjandaDashboardViewModel();

				// Dinamik verilerden istatistikleri al
				if (dashboardData != null)
				{
					var stats = (dynamic)dashboardData;
					dashboard.BugunkuEtkinlikler = stats.BugunkuEtkinlikler ?? 0;
					dashboard.BugunkuGorevler = stats.BugunkuGorevler ?? 0;
					dashboard.GecmisGorevler = stats.GecmisGorevler ?? 0;
					dashboard.AktifGorevler = stats.AktifGorevler ?? 0;
					dashboard.TamamlananGorevler = stats.TamamlananGorevler ?? 0;
				}

				// Bugünkü ajanda
				dashboard.BugunkuAjanda = bugunkuEtkinlikler.Select(a => new AjandaListViewModel
				{
					Id = a.Id,
					Baslik = a.Baslik,
					BaslangicTarihi = a.BaslangicTarihi,
					BitisTarihi = a.BitisTarihi,
					TamGunMu = a.TamGunMu,
					Turu = a.Turu,
					Durumu = a.Durumu,
					Onceligi = a.Onceligi,
					Renk = a.Renk
				}).ToList();

				// Yaklaşan etkinlikler
				if (yaklasanEtkinlikler != null)
				{
					dashboard.YaklasanEtkinlikler = yaklasanEtkinlikler.Cast<dynamic>().Select(e => new AjandaListViewModel
					{
						Id = (int)e.Id,
						Baslik = (string)e.Baslik,
						BaslangicTarihi = (DateTime)e.BaslangicTarihi,
						Turu = (string)e.Turu,
						Onceligi = (string)e.Onceligi
					}).ToList();
				}

				// Öncelikli görevler
				dashboard.OncelikliGorevler = aktifGorevler.Where(g => g.Onceligi == "Acil" || g.Onceligi == "Yüksek")
					.Select(g => new GorevListViewModel
					{
						Id = g.Id,
						Baslik = g.Baslik,
						BaslangicTarihi = g.BaslangicTarihi,
						BitisTarihi = g.BitisTarihi,
						Durumu = g.Durumu,
						Onceligi = g.Onceligi,
						TamamlanmaYuzdesi = g.TamamlanmaYuzdesi
					}).ToList();

				return View(dashboard);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Dashboard yüklenirken hata");
				TempData["Error"] = "Dashboard yüklenirken bir hata oluştu.";
				return View(new AjandaDashboardViewModel());
			}
		}

		public async Task<IActionResult> Details(int id)
		{
			try
			{
				var ajanda = await _ajandaService.GetAjandaByIdAsync(id);
				if (ajanda == null)
				{
					TempData["Error"] = "Ajanda kaydı bulunamadı.";
					return RedirectToAction(nameof(Index));
				}

				var viewModel = new AjandaViewModel
				{
					Id = ajanda.Id,
					Baslik = ajanda.Baslik,
					Aciklama = ajanda.Aciklama,
					BaslangicTarihi = ajanda.BaslangicTarihi,
					BitisTarihi = ajanda.BitisTarihi,
					TamGunMu = ajanda.TamGunMu,
					Turu = ajanda.Turu,
					Durumu = ajanda.Durumu,
					Onceligi = ajanda.Onceligi,
					Konum = ajanda.Konum,
					Renk = ajanda.Renk,
					HatirlaticiVarMi = ajanda.HatirlaticiVarMi,
					HatirlaticiDakika = ajanda.HatirlaticiDakika,
					HatirlaticiTuru = ajanda.HatirlaticiTuru,
					TekrarEdenMi = ajanda.TekrarEdenMi,
					TekrarTuru = ajanda.TekrarTuru,
					TekrarBitis = ajanda.TekrarBitis,
					Notlar = ajanda.Notlar,
					TamamlanmaYuzdesi = ajanda.TamamlanmaYuzdesi,
					OlusturmaTarihi = ajanda.OlusturmaTarihi,
					GuncellemeTarihi = ajanda.GuncellemeTarihi
				};

				return View(viewModel);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Ajanda detayı yüklenirken hata: {Id}", id);
				TempData["Error"] = "Ajanda detayı yüklenirken bir hata oluştu.";
				return RedirectToAction(nameof(Index));
			}
		}

		public IActionResult Create()
		{
			var model = new AjandaViewModel();
			return View(model);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Create(AjandaViewModel model)
		{
			if (ModelState.IsValid)
			{
				try
				{
					var ajanda = new Ajanda
					{
						Baslik = model.Baslik,
						Aciklama = model.Aciklama,
						BaslangicTarihi = model.BaslangicTarihi,
						BitisTarihi = model.BitisTarihi,
						TamGunMu = model.TamGunMu,
						Turu = model.Turu,
						Durumu = model.Durumu,
						Onceligi = model.Onceligi,
						Konum = model.Konum,
						Renk = model.Renk,
						HatirlaticiVarMi = model.HatirlaticiVarMi,
						HatirlaticiDakika = model.HatirlaticiDakika,
						HatirlaticiTuru = model.HatirlaticiTuru,
						TekrarEdenMi = model.TekrarEdenMi,
						TekrarTuru = model.TekrarTuru,
						TekrarBitis = model.TekrarBitis,
						Notlar = model.Notlar,
						TamamlanmaYuzdesi = model.TamamlanmaYuzdesi,
						OlusturanKullaniciId = 1 // TODO: Get from session
					};

					var id = await _ajandaService.CreateAjandaAsync(ajanda);
					TempData["Success"] = "Ajanda kaydı başarıyla oluşturuldu.";
					return RedirectToAction(nameof(Details), new { id });
				}
				catch (Exception ex)
				{
					_logger.LogError(ex, "Ajanda oluşturulurken hata");
					ModelState.AddModelError("", "Ajanda oluşturulurken bir hata oluştu.");
				}
			}

			return View(model);
		}

		public async Task<IActionResult> Edit(int id)
		{
			try
			{
				var ajanda = await _ajandaService.GetAjandaByIdAsync(id);
				if (ajanda == null)
				{
					TempData["Error"] = "Ajanda kaydı bulunamadı.";
					return RedirectToAction(nameof(Index));
				}

				var model = new AjandaViewModel
				{
					Id = ajanda.Id,
					Baslik = ajanda.Baslik,
					Aciklama = ajanda.Aciklama,
					BaslangicTarihi = ajanda.BaslangicTarihi,
					BitisTarihi = ajanda.BitisTarihi,
					TamGunMu = ajanda.TamGunMu,
					Turu = ajanda.Turu,
					Durumu = ajanda.Durumu,
					Onceligi = ajanda.Onceligi,
					Konum = ajanda.Konum,
					Renk = ajanda.Renk,
					HatirlaticiVarMi = ajanda.HatirlaticiVarMi,
					HatirlaticiDakika = ajanda.HatirlaticiDakika,
					HatirlaticiTuru = ajanda.HatirlaticiTuru,
					TekrarEdenMi = ajanda.TekrarEdenMi,
					TekrarTuru = ajanda.TekrarTuru,
					TekrarBitis = ajanda.TekrarBitis,
					Notlar = ajanda.Notlar,
					TamamlanmaYuzdesi = ajanda.TamamlanmaYuzdesi
				};

				return View(model);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Ajanda düzenleme sayfası yüklenirken hata: {Id}", id);
				TempData["Error"] = "Ajanda bilgileri yüklenirken bir hata oluştu.";
				return RedirectToAction(nameof(Index));
			}
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Edit(AjandaViewModel model)
		{
			if (ModelState.IsValid)
			{
				try
				{
					var ajanda = new Ajanda
					{
						Id = model.Id,
						Baslik = model.Baslik,
						Aciklama = model.Aciklama,
						BaslangicTarihi = model.BaslangicTarihi,
						BitisTarihi = model.BitisTarihi,
						TamGunMu = model.TamGunMu,
						Turu = model.Turu,
						Durumu = model.Durumu,
						Onceligi = model.Onceligi,
						Konum = model.Konum,
						Renk = model.Renk,
						HatirlaticiVarMi = model.HatirlaticiVarMi,
						HatirlaticiDakika = model.HatirlaticiDakika,
						HatirlaticiTuru = model.HatirlaticiTuru,
						TekrarEdenMi = model.TekrarEdenMi,
						TekrarTuru = model.TekrarTuru,
						TekrarBitis = model.TekrarBitis,
						Notlar = model.Notlar,
						TamamlanmaYuzdesi = model.TamamlanmaYuzdesi
					};

					await _ajandaService.UpdateAjandaAsync(ajanda);
					TempData["Success"] = "Ajanda kaydı başarıyla güncellendi.";
					return RedirectToAction(nameof(Details), new { id = model.Id });
				}
				catch (Exception ex)
				{
					_logger.LogError(ex, "Ajanda güncellenirken hata: {Id}", model.Id);
					ModelState.AddModelError("", "Ajanda güncellenirken bir hata oluştu.");
				}
			}

			return View(model);
		}

		[HttpPost]
		public async Task<IActionResult> Delete(int id)
		{
			try
			{
				await _ajandaService.DeleteAjandaAsync(id);
				return Json(new { success = true, message = "Ajanda kaydı başarıyla silindi!" });
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Ajanda silme hatası: {Id}", id);
				return Json(new { success = false, message = "Silme işlemi başarısız!" });
			}
		}

		public async Task<IActionResult> Gorevler()
		{
			try
			{
				var aktifGorevler = await _ajandaService.GetActiveTasksAsync();
				var gecmisGorevler = await _ajandaService.GetOverdueTasksAsync();

				var viewModel = new
				{
					AktifGorevler = aktifGorevler.Select(g => new GorevListViewModel
					{
						Id = g.Id,
						Baslik = g.Baslik,
						Aciklama = g.Aciklama,
						BaslangicTarihi = g.BaslangicTarihi,
						BitisTarihi = g.BitisTarihi,
						Durumu = g.Durumu,
						Onceligi = g.Onceligi,
						TamamlanmaYuzdesi = g.TamamlanmaYuzdesi
					}).ToList(),
					GecmisGorevler = gecmisGorevler.Select(g => new GorevListViewModel
					{
						Id = g.Id,
						Baslik = g.Baslik,
						Aciklama = g.Aciklama,
						BaslangicTarihi = g.BaslangicTarihi,
						BitisTarihi = g.BitisTarihi,
						Durumu = g.Durumu,
						Onceligi = g.Onceligi,
						TamamlanmaYuzdesi = g.TamamlanmaYuzdesi
					}).ToList()
				};

				return View(viewModel);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Görevler sayfası yüklenirken hata");
				TempData["Error"] = "Görevler yüklenirken bir hata oluştu.";
				return View();
			}
		}

		public async Task<IActionResult> Hatirlaticilar()
		{
			try
			{
				var bekleyenHatirlaticilar = await _ajandaService.GetPendingRemindersAsync();

				var viewModel = bekleyenHatirlaticilar.Select(h => new HatirlaticiViewModel
				{
					Id = h.Id,
					AjandaId = h.AjandaId,
					HatirlatmaTarihi = h.HatirlatmaTarihi,
					HatirlatmaTuru = h.HatirlatmaTuru,
					Mesaj = h.Mesaj,
					GonderildiMi = h.GonderildiMi,
					GonderimTarihi = h.GonderimTarihi
				}).ToList();

				return View(viewModel);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Hatırlatıcılar sayfası yüklenirken hata");
				TempData["Error"] = "Hatırlatıcılar yüklenirken bir hata oluştu.";
				return View(new List<HatirlaticiViewModel>());
			}
		}

		// AJAX Endpoints
		[HttpPost]
		public async Task<IActionResult> CompleteTask(int id)
		{
			try
			{
				await _ajandaService.CompleteTaskAsync(id);
				return Json(new { success = true, message = "Görev tamamlandı!" });
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Görev tamamlama hatası: {Id}", id);
				return Json(new { success = false, message = "İşlem başarısız!" });
			}
		}

		[HttpPost]
		public async Task<IActionResult> SetTaskPriority(int id, string priority)
		{
			try
			{
				await _ajandaService.SetTaskPriorityAsync(id, priority);
				return Json(new { success = true, message = "Öncelik güncellendi!" });
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Görev öncelik güncelleme hatası: {Id}", id);
				return Json(new { success = false, message = "İşlem başarısız!" });
			}
		}

		[HttpGet]
		public async Task<IActionResult> GetCalendarEvents(DateTime start, DateTime end)
		{
			try
			{
				var events = await _ajandaService.GetCalendarEventsAsync(start);
				return Json(events);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Takvim etkinlikleri alınırken hata");
				return Json(new List<object>());
			}
		}

		[HttpPost]
		public async Task<IActionResult> HizliEtkinlik(HizliEtkinlikViewModel model)
		{
			try
			{
				var ajanda = new Ajanda
				{
					Baslik = model.Baslik,
					Aciklama = model.Aciklama,
					BaslangicTarihi = model.Tarih.Date.Add(model.Saat),
					BitisTarihi = model.Tarih.Date.Add(model.Saat).AddMinutes(model.Sure),
					Turu = model.Turu,
					Durumu = "Planlandı",
					Onceligi = "Normal",
					HatirlaticiVarMi = model.HatirlaticiVarMi,
					HatirlaticiDakika = model.HatirlaticiVarMi ? 15 : null,
					HatirlaticiTuru = "Email",
					OlusturanKullaniciId = 1 // TODO: Get from session
				};

				var id = await _ajandaService.CreateAjandaAsync(ajanda);
				return Json(new { success = true, message = "Etkinlik oluşturuldu!", id });
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Hızlı etkinlik oluşturma hatası");
				return Json(new { success = false, message = "İşlem başarısız!" });
			}
		}

		[HttpGet]
		public async Task<IActionResult> GetDailyEvents(DateTime date)
		{
			try
			{
				var events = await _ajandaService.GetDailyEventsAsync(date);
				var result = events.Select(e => new
				{
					id = e.Id,
					title = e.Baslik,
					start = e.BaslangicTarihi,
					end = e.BitisTarihi,
					type = e.Turu,
					status = e.Durumu,
					priority = e.Onceligi,
					color = e.Renk
				});

				return Json(result);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Günlük etkinlikler alınırken hata");
				return Json(new List<object>());
			}
		}
	}
}