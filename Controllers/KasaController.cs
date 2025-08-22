// Controllers/KasaController.cs
using Dapper;
using KTSWeb.Data;
using KTSWeb.Exceptions;
using KTSWeb.Models.Entities;
using KTSWeb.Models.ViewModels;
using KTSWeb.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;

namespace KTSWeb.Controllers
{
	public class KasaController : Controller
	{
		private readonly IKasaService _kasaService;
		private readonly IRepository<Cari> _cariRepository;
		private readonly ILogger<KasaController> _logger;
		private readonly string _connectionString;

		public KasaController(
			IKasaService kasaService,
			IRepository<Cari> cariRepository,
			ILogger<KasaController> logger,
			string connectionString)
		{
			_kasaService = kasaService;
			_cariRepository = cariRepository;
			_logger = logger;
			_connectionString = connectionString;
		}

		#region Kasa Tanımları

		public async Task<IActionResult> Index()
		{
			var kasalar = await _kasaService.GetAktifKasalarAsync();
			var bakiyeler = await _kasaService.GetTumKasaBakiyeleriAsync();

			ViewBag.Bakiyeler = bakiyeler;
			ViewBag.ToplamBakiye = bakiyeler.Sum(b => b.TutarTL);

			return View(kasalar);
		}

		public async Task<IActionResult> Create()
		{
			var paraBirimleri = await _kasaService.GetParaBirimleriAsync();
			ViewBag.ParaBirimleri = paraBirimleri;

			var model = new KasaTanim
			{
				ParaBirimi = "TRY",
				KasaTuru = "Nakit",
				Aktif = true
			};

			return View(model);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Create(KasaTanim kasa)
		{
			if (ModelState.IsValid)
			{
				try
				{
					await _kasaService.CreateKasaAsync(kasa);
					TempData["Success"] = "Kasa başarıyla oluşturuldu.";
					return RedirectToAction(nameof(Index));
				}
				catch (DuplicateEntryException ex)
				{
					ModelState.AddModelError("KasaAdi", ex.UserFriendlyMessage);
				}
				catch (Exception ex)
				{
					_logger.LogError(ex, "Kasa oluşturulurken hata");
					TempData["Error"] = "Kasa oluşturulurken bir hata oluştu.";
				}
			}

			var paraBirimleri = await _kasaService.GetParaBirimleriAsync();
			ViewBag.ParaBirimleri = paraBirimleri;
			return View(kasa);
		}

		public async Task<IActionResult> Edit(int id)
		{
			var kasa = await _kasaService.GetKasaByIdAsync(id);
			if (kasa == null)
				return NotFound();

			var paraBirimleri = await _kasaService.GetParaBirimleriAsync();
			ViewBag.ParaBirimleri = paraBirimleri;

			return View(kasa);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Edit(KasaTanim kasa)
		{
			if (ModelState.IsValid)
			{
				try
				{
					await _kasaService.UpdateKasaAsync(kasa);
					TempData["Success"] = "Kasa başarıyla güncellendi.";
					return RedirectToAction(nameof(Index));
				}
				catch (Exception ex)
				{
					_logger.LogError(ex, "Kasa güncellenirken hata");
					TempData["Error"] = "Kasa güncellenirken bir hata oluştu.";
				}
			}

			var paraBirimleri = await _kasaService.GetParaBirimleriAsync();
			ViewBag.ParaBirimleri = paraBirimleri;
			return View(kasa);
		}

		[HttpPost]
		public async Task<IActionResult> Delete(int id)
		{
			try
			{
				await _kasaService.DeleteKasaAsync(id);
				return Json(new { success = true, message = "Kasa başarıyla silindi!" });
			}
			catch (BusinessLogicException ex)
			{
				return Json(new { success = false, message = ex.UserFriendlyMessage });
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Kasa silinirken hata");
				return Json(new { success = false, message = "Silme işlemi başarısız!" });
			}
		}

		#endregion

		#region Kasa Hareketleri

		public async Task<IActionResult> Hareketler(int kasaId, DateTime? baslangic = null, DateTime? bitis = null, int page = 1)
		{
			var kasa = await _kasaService.GetKasaByIdAsync(kasaId);
			if (kasa == null)
				return NotFound();

			// Tarih filtresi - varsayılan bu ay
			if (!baslangic.HasValue)
				baslangic = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
			if (!bitis.HasValue)
				bitis = DateTime.Now;

			var hareketler = await _kasaService.GetKasaHareketleriAsync(kasaId, baslangic, bitis);
			var cariler = await _cariRepository.GetAllAsync();

			ViewBag.Kasa = kasa;
			ViewBag.Cariler = cariler.ToDictionary(c => c.Id, c => c.CariAdi);
			ViewBag.Baslangic = baslangic?.ToString("yyyy-MM-dd");
			ViewBag.Bitis = bitis?.ToString("yyyy-MM-dd");
			ViewBag.Page = page;

			return View(hareketler);
		}

		public async Task<IActionResult> HareketEkle(int kasaId)
		{
			var kasa = await _kasaService.GetKasaByIdAsync(kasaId);
			if (kasa == null)
				return NotFound();

			var cariler = await _cariRepository.GetAllAsync();
			ViewBag.Kasa = kasa;
			ViewBag.Cariler = cariler;

			var model = new KasaHareketi
			{
				KasaId = kasaId,
				ParaBirimi = kasa.ParaBirimi,
				Tarih = DateTime.Now
			};

			return View(model);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> HareketEkle(KasaHareketi hareket)
		{
			if (ModelState.IsValid)
			{
				try
				{
					await _kasaService.AddKasaHareketiAsync(hareket);
					TempData["Success"] = "Hareket başarıyla eklendi.";
					return RedirectToAction(nameof(Hareketler), new { kasaId = hareket.KasaId });
				}
				catch (Exception ex)
				{
					_logger.LogError(ex, "Kasa hareketi eklenirken hata");
					TempData["Error"] = "Hareket eklenirken bir hata oluştu.";
				}
			}

			var kasa = await _kasaService.GetKasaByIdAsync(hareket.KasaId);
			var cariler = await _cariRepository.GetAllAsync();
			ViewBag.Kasa = kasa;
			ViewBag.Cariler = cariler;

			return View(hareket);
		}

		public async Task<IActionResult> HareketDuzenle(int id)
		{
			using var connection = new SqliteConnection(_connectionString);
			var hareket = await connection.QueryFirstOrDefaultAsync<KasaHareketi>(
				"SELECT * FROM KasaHareketi WHERE Id = @Id", new { Id = id });

			if (hareket == null)
				return NotFound();

			var kasa = await _kasaService.GetKasaByIdAsync(hareket.KasaId);
			var cariler = await _cariRepository.GetAllAsync();
			ViewBag.Kasa = kasa;
			ViewBag.Cariler = cariler;

			return View(hareket);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> HareketDuzenle(KasaHareketi hareket)
		{
			if (ModelState.IsValid)
			{
				try
				{
					await _kasaService.UpdateKasaHareketiAsync(hareket);
					TempData["Success"] = "Hareket başarıyla güncellendi.";
					return RedirectToAction(nameof(Hareketler), new { kasaId = hareket.KasaId });
				}
				catch (Exception ex)
				{
					_logger.LogError(ex, "Kasa hareketi güncellenirken hata");
					TempData["Error"] = "Hareket güncellenirken bir hata oluştu.";
				}
			}

			var kasa = await _kasaService.GetKasaByIdAsync(hareket.KasaId);
			var cariler = await _cariRepository.GetAllAsync();
			ViewBag.Kasa = kasa;
			ViewBag.Cariler = cariler;

			return View(hareket);
		}

		[HttpPost]
		public async Task<IActionResult> HareketSil(int id)
		{
			try
			{
				await _kasaService.DeleteKasaHareketiAsync(id);
				return Json(new { success = true, message = "Hareket başarıyla silindi!" });
			}
			catch (KeyNotFoundException)
			{
				return Json(new { success = false, message = "Hareket bulunamadı!" });
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Kasa hareketi silinirken hata");
				return Json(new { success = false, message = "Silme işlemi başarısız!" });
			}
		}

		#endregion

		#region Transfer İşlemleri

		public async Task<IActionResult> Transfer()
		{
			var kasalar = await _kasaService.GetAktifKasalarAsync();
			ViewBag.Kasalar = kasalar;

			var model = new KasaTransferViewModel
			{
				Tarih = DateTime.Now
			};

			return View(model);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Transfer(KasaTransferViewModel model)
		{
			if (ModelState.IsValid)
			{
				try
				{
					await _kasaService.KasaTransferAsync(model);
					TempData["Success"] = "Transfer işlemi başarıyla tamamlandı.";
					return RedirectToAction(nameof(Index));
				}
				catch (BusinessLogicException ex) when (ex.Message.Contains("yetersiz bakiye"))
				{
					ModelState.AddModelError("Tutar", ex.UserFriendlyMessage);
				}
				catch (BusinessLogicException ex)
				{
					ModelState.AddModelError("", ex.UserFriendlyMessage);
				}
				catch (Exception ex)
				{
					_logger.LogError(ex, "Transfer işlemi sırasında hata");
					TempData["Error"] = "Transfer işlemi sırasında bir hata oluştu.";
				}
			}

			var kasalar = await _kasaService.GetAktifKasalarAsync();
			ViewBag.Kasalar = kasalar;
			return View(model);
		}

		#endregion

		#region AJAX İşlemleri

		[HttpPost]
		public async Task<IActionResult> HizliIslem([FromBody] HizliKasaIslemModel model)
		{
			try
			{
				if (!ModelState.IsValid)
				{
					var errors = ModelState
						.Where(x => x.Value?.Errors.Count > 0)
						.ToDictionary(
							kvp => kvp.Key,
							kvp => kvp.Value?.Errors.Select(e => e.ErrorMessage).ToList() ?? new List<string>()
						);

					return Json(new { success = false, errors });
				}

				var hareket = new KasaHareketi
				{
					KasaId = model.KasaId,
					IslemTipi = model.IslemTipi,
					Aciklama = model.Aciklama,
					Tutar = model.Tutar,
					CariId = model.CariId,
					Tarih = DateTime.Now
				};

				await _kasaService.AddKasaHareketiAsync(hareket);

				// Güncel bakiyeyi al
				var yeniBakiye = await _kasaService.GetKasaBakiyeAsync(model.KasaId);

				return Json(new
				{
					success = true,
					message = $"{model.IslemTipi} işlemi başarıyla kaydedildi!",
					yeniBakiye = yeniBakiye
				});
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Hızlı kasa işlemi hatası");
				return Json(new { success = false, message = "İşlem kaydedilirken hata oluştu!" });
			}
		}

		[HttpGet]
		public async Task<IActionResult> GetKasaBakiye(int kasaId)
		{
			try
			{
				var bakiye = await _kasaService.GetKasaBakiyeAsync(kasaId);
				return Json(new { success = true, bakiye });
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Kasa bakiyesi alınırken hata");
				return Json(new { success = false, message = "Bakiye alınamadı!" });
			}
		}

		[HttpGet]
		public async Task<IActionResult> GetKasaOzet(int kasaId, DateTime tarih)
		{
			try
			{
				var ozet = await _kasaService.GetKasaOzetAsync(kasaId, tarih);
				return Json(new { success = true, data = ozet });
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Kasa özeti alınırken hata");
				return Json(new { success = false, message = "Özet alınamadı!" });
			}
		}

		#endregion

		#region Helper Methods

		private async Task<object> GetKasaStatistics()
		{
			try
			{
				using var connection = new SqliteConnection(_connectionString);

				var today = DateTime.Now.Date;
				var thisMonth = new DateTime(today.Year, today.Month, 1);

				var stats = await connection.QueryFirstAsync(@"
                    SELECT 
                        COALESCE(SUM(CASE WHEN kh.IslemTipi = 'Gelir' AND DATE(kh.Tarih) = @today THEN kh.TutarTL END), 0) as BugunGelir,
                        COALESCE(SUM(CASE WHEN kh.IslemTipi = 'Gider' AND DATE(kh.Tarih) = @today THEN kh.TutarTL END), 0) as BugunGider,
                        COALESCE(SUM(CASE WHEN kh.IslemTipi = 'Gelir' AND DATE(kh.Tarih) >= @thisMonth THEN kh.TutarTL END), 0) as AylikGelir,
                        COALESCE(SUM(CASE WHEN kh.IslemTipi = 'Gider' AND DATE(kh.Tarih) >= @thisMonth THEN kh.TutarTL END), 0) as AylikGider,
                        COALESCE(SUM(kt.MevcutBakiye), 0) as ToplamBakiye
                    FROM KasaHareketi kh
                    LEFT JOIN KasaTanim kt ON kh.KasaId = kt.Id
                    WHERE kt.Aktif = 1",
					new { today = today.ToString("yyyy-MM-dd"), thisMonth = thisMonth.ToString("yyyy-MM-dd") });

				return stats;
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Kasa istatistikleri alınırken hata");
				return new { BugunGelir = 0m, BugunGider = 0m, AylikGelir = 0m, AylikGider = 0m, ToplamBakiye = 0m };
			}
		}

		#endregion
	}

	// ViewModel for AJAX operations
	public class HizliKasaIslemModel
	{
		public int KasaId { get; set; }
		public string IslemTipi { get; set; } = "";
		public string Aciklama { get; set; } = "";
		public decimal Tutar { get; set; }
		public int? CariId { get; set; }
	}
}