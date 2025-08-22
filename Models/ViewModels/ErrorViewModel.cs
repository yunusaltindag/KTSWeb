namespace KTSWeb.Models.ViewModels
{
	public class ErrorViewModel
	{
		public int StatusCode { get; set; }
		public string Message { get; set; }
		public string? RequestId { get; set; }
		public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);

		public string GetUserFriendlyTitle()
		{
			return StatusCode switch
			{
				400 => "Geçersiz İstek",
				401 => "Giriş Gerekli",
				403 => "Erişim Engellendi",
				404 => "Sayfa Bulunamadı",
				500 => "Sistem Hatası",
				_ => "Beklenmeyen Hata"
			};
		}

		public string GetUserFriendlyDescription()
		{
			return StatusCode switch
			{
				400 => "Gönderdiğiniz bilgilerde bir sorun var. Lütfen kontrol edip tekrar deneyin.",
				401 => "Bu sayfayı görüntülemek için giriş yapmanız gerekiyor.",
				403 => "Bu sayfayı görüntüleme yetkiniz bulunmuyor.",
				404 => "Aradığınız sayfa bulunamadı veya kaldırılmış olabilir.",
				500 => "Sistemde geçici bir sorun oluştu. Lütfen daha sonra tekrar deneyin.",
				_ => "Beklenmeyen bir hata oluştu. Sorun devam ederse lütfen destek ile iletişime geçin."
			};
		}

		public string GetIcon()
		{
			return StatusCode switch
			{
				400 => "fas fa-exclamation-triangle",
				401 => "fas fa-lock",
				403 => "fas fa-ban",
				404 => "fas fa-search",
				500 => "fas fa-tools",
				_ => "fas fa-bug"
			};
		}

		public string GetColorClass()
		{
			return StatusCode switch
			{
				400 => "warning",
				401 => "info",
				403 => "danger",
				404 => "secondary",
				500 => "danger",
				_ => "dark"
			};
		}
	}

}
