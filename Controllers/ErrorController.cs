using KTSWeb.Models;
using KTSWeb.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace KTSWeb.Controllers
{
	public class ErrorController : Controller
	{
		private readonly ILogger<ErrorController> _logger;

		public ErrorController(ILogger<ErrorController> logger)
		{
			_logger = logger;
		}

		[Route("{statusCode?}")]
		public IActionResult Index(int? statusCode, string? message)
		{
			var model = new ErrorViewModel
			{
				StatusCode = statusCode ?? 500,
				Message = message ?? GetDefaultMessage(statusCode ?? 500),
				RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
			};

			_logger.LogWarning("Hata sayfası gösteriliyor - StatusCode: {StatusCode}, Message: {Message}",
				model.StatusCode, model.Message);

			return View(model);
		}

		private static string GetDefaultMessage(int statusCode)
		{
			return statusCode switch
			{
				400 => "Geçersiz istek",
				401 => "Yetkilendirme gerekli",
				403 => "Erişim reddedildi",
				404 => "Sayfa bulunamadı",
				500 => "Sunucu hatası",
				_ => "Bir hata oluştu"
			};
		}

		private string GetDefaultErrorMessage(int statusCode)
		{
			return statusCode switch
			{
				400 => "Geçersiz istek",
				401 => "Giriş yapmanız gerekiyor",
				403 => "Bu işlem için yetkiniz bulunmuyor",
				404 => "Sayfa bulunamadı",
				408 => "İstek zaman aşımına uğradı",
				413 => "Dosya boyutu çok büyük",
				429 => "Çok fazla istek gönderdiniz",
				500 => "Sunucu hatası oluştu",
				502 => "Sunucu geçici olarak erişilemez",
				503 => "Servis geçici olarak kullanılamıyor",
				_ => "Beklenmeyen bir hata oluştu"
			};
		}
	}
}
