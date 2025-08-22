using Microsoft.AspNetCore.Mvc;
using KTSWeb.Models.Entities;
using KTSWeb.Data;
using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Controllers
{
	public class IletisimController : Controller
	{
		private readonly IRepository<Cari> _cariRepository;
		private readonly ILogger<IletisimController> _logger;

		public IletisimController(
			IRepository<Cari> cariRepository,
			ILogger<IletisimController> logger)
		{
			_cariRepository = cariRepository;
			_logger = logger;
		}

		#region Temel İletişim Sayfaları

		[HttpGet]
		public async Task<IActionResult> MailGonder()
		{
			ViewBag.Cariler = await _cariRepository.GetAllAsync();
			return View();
		}

		[HttpGet]
		public async Task<IActionResult> SmsGonder()
		{
			ViewBag.Cariler = await _cariRepository.GetAllAsync();
			return View();
		}

		[HttpGet]
		public IActionResult Ajanda()
		{
			return View();
		}

		#endregion

		#region Basit Mail İşlemleri (Geçici)

		[HttpPost]
		public IActionResult TekliMailGonder([FromBody] TekliMailModel model)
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

					return Json(new
					{
						success = false,
						error = new
						{
							Message = "Doğrulama hatası oluştu",
							ValidationErrors = errors
						}
					});
				}

				// Geçici implementasyon - gerçek mail servisi henüz yok
				_logger.LogInformation("Mail gönderilecek: {Alici} - {Konu}", model.AliciEmail, model.Konu);

				return Json(new
				{
					success = true,
					message = "Mail başarıyla gönderildi (simülasyon)"
				});
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Mail gönderimi hatası");
				return Json(new
				{
					success = false,
					error = new { Message = "Mail gönderilemedi" }
				});
			}
		}

		[HttpPost]
		public IActionResult TopluMailGonder([FromBody] TopluMailModel model)
		{
			try
			{
				// Geçici implementasyon
				_logger.LogInformation("Toplu mail gönderilecek: {Konu}", model.Konu);

				return Json(new
				{
					success = true,
					message = "Toplu mail gönderildi (simülasyon)"
				});
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Toplu mail hatası");
				return Json(new
				{
					success = false,
					error = new { Message = "Toplu mail gönderilemedi" }
				});
			}
		}

		#endregion

		#region Basit SMS İşlemleri (Geçici)

		[HttpPost]
		public IActionResult TekliSmsGonder([FromBody] TekliSmsModel model)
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

					return Json(new
					{
						success = false,
						error = new
						{
							Message = "Doğrulama hatası oluştu",
							ValidationErrors = errors
						}
					});
				}

				// Geçici implementasyon
				_logger.LogInformation("SMS gönderilecek: {Telefon} - {Mesaj}", model.TelefonNo, model.Mesaj);

				return Json(new
				{
					success = true,
					message = "SMS başarıyla gönderildi (simülasyon)"
				});
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "SMS gönderimi hatası");
				return Json(new
				{
					success = false,
					error = new { Message = "SMS gönderilemedi" }
				});
			}
		}

		[HttpPost]
		public IActionResult TopluSmsGonder([FromBody] TopluSmsModel model)
		{
			try
			{
				// Geçici implementasyon
				_logger.LogInformation("Toplu SMS gönderilecek: {Mesaj}", model.Mesaj);

				return Json(new
				{
					success = true,
					message = "Toplu SMS gönderildi (simülasyon)"
				});
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Toplu SMS hatası");
				return Json(new
				{
					success = false,
					error = new { Message = "Toplu SMS gönderilemedi" }
				});
			}
		}

		#endregion

		#region Ajanda İşlemleri (Geçici)

		[HttpGet]
		public IActionResult GetCalendarEvents(DateTime month)
		{
			// Geçici veri döndür
			var events = new[]
			{
				new
				{
					id = 1,
					title = "Örnek Toplantı",
					start = DateTime.Now.ToString("yyyy-MM-dd"),
					color = "#3B82F6"
				}
			};

			return Json(events);
		}

		[HttpPost]
		public IActionResult EtkinlikOlustur([FromBody] AjandaModel model)
		{
			try
			{
				_logger.LogInformation("Etkinlik oluşturulacak: {Baslik}", model.Baslik);

				return Json(new
				{
					success = true,
					message = "Etkinlik başarıyla oluşturuldu (simülasyon)",
					id = new Random().Next(1, 1000)
				});
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Etkinlik oluşturma hatası");
				return Json(new
				{
					success = false,
					error = new { Message = "Etkinlik oluşturulamadı" }
				});
			}
		}

		[HttpGet]
		public IActionResult GetDashboardStats()
		{
			// Geçici istatistikler
			var stats = new
			{
				AktifGorevler = 5,
				BugunTamamlanan = 2,
				GecmisGorevler = 1,
				BugunRandevular = 3,
				HaftaEtkinlikleri = 12
			};

			return Json(stats);
		}

		#endregion

		#region Ayarlar (Geçici)

		[HttpGet]
		public IActionResult MailAyarlari()
		{
			return View();
		}

		[HttpGet]
		public IActionResult SmsAyarlari()
		{
			return View();
		}

		[HttpGet]
		public IActionResult Sablonlar()
		{
			return View();
		}

		#endregion
	}

	#region Model Classes

	public class TekliMailModel
	{
		[Required(ErrorMessage = "Alıcı email adresi zorunludur")]
		[EmailAddress(ErrorMessage = "Geçerli bir email adresi girin")]
		public string AliciEmail { get; set; }

		public string? AliciAdi { get; set; }

		[Required(ErrorMessage = "Konu zorunludur")]
		public string Konu { get; set; }

		[Required(ErrorMessage = "İçerik zorunludur")]
		public string Icerik { get; set; }

		public List<string>? EkDosyalar { get; set; }
	}

	public class TopluMailModel
	{
		public string? KampanyaAdi { get; set; }

		[Required(ErrorMessage = "Konu zorunludur")]
		public string Konu { get; set; }

		[Required(ErrorMessage = "İçerik zorunludur")]
		public string Icerik { get; set; }

		public bool TumCariler { get; set; }

		public List<int>? SeciliCariIdler { get; set; }
	}

	public class TekliSmsModel
	{
		[Required(ErrorMessage = "Telefon numarası zorunludur")]
		[Phone(ErrorMessage = "Geçerli bir telefon numarası girin")]
		public string TelefonNo { get; set; }

		public string? AliciAdi { get; set; }

		[Required(ErrorMessage = "Mesaj zorunludur")]
		[StringLength(500, ErrorMessage = "Mesaj en fazla 500 karakter olabilir")]
		public string Mesaj { get; set; }
	}

	public class TopluSmsModel
	{
		public string? KampanyaAdi { get; set; }

		[Required(ErrorMessage = "Mesaj zorunludur")]
		[StringLength(500, ErrorMessage = "Mesaj en fazla 500 karakter olabilir")]
		public string Mesaj { get; set; }

		public bool TumCariler { get; set; }

		public List<int>? SeciliCariIdler { get; set; }
	}

	public class AjandaModel
	{
		[Required(ErrorMessage = "Başlık zorunludur")]
		public string Baslik { get; set; }

		public string? Aciklama { get; set; }

		[Required(ErrorMessage = "Başlangıç tarihi zorunludur")]
		public DateTime BaslangicTarihi { get; set; }

		public DateTime? BitisTarihi { get; set; }

		public string Turu { get; set; } = "Görev";

		public string Onceligi { get; set; } = "Normal";

		public string Renk { get; set; } = "#3B82F6";

		public bool TamGunMu { get; set; } = false;

		public int? CariId { get; set; }

		public string? Konum { get; set; }
	}

	#endregion
}