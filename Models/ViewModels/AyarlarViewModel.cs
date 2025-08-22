using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.ViewModels
{
	public class AyarlarViewModel
	{
		[Display(Name = "Firma Adı")]
		[Required(ErrorMessage = "Firma adı zorunludur")]
		public string FirmaAdi { get; set; }

		[Display(Name = "Firma Adresi")]
		public string FirmaAdres { get; set; }

		[Display(Name = "Telefon")]
		public string FirmaTelefon { get; set; }

		[Display(Name = "E-posta")]
		[EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz")]
		public string FirmaEmail { get; set; }

		[Display(Name = "Web Sitesi")]
		public string FirmaWebsite { get; set; }

		[Display(Name = "Vergi Numarası")]
		public string VergiNo { get; set; }

		[Display(Name = "Vergi Dairesi")]
		public string VergiDairesi { get; set; }

		[Display(Name = "Logo")]
		public IFormFile LogoFile { get; set; }

		public string MevcutLogo { get; set; }

		[Display(Name = "Fatura Açıklama")]
		public string FaturaAciklama { get; set; }

		[Display(Name = "Otomatik Döviz Güncellemesi")]
		public bool OtomatikDovizGuncelle { get; set; }

		[Display(Name = "Döviz Güncelleme Saati")]
		public TimeSpan DovizGuncellemeSaati { get; set; } = new TimeSpan(14, 30, 0);

		[Display(Name = "Varsayılan Para Birimi")]
		public string VarsayilanDoviz { get; set; } = "TRY";

		[Display(Name = "KDV Oranı (%)")]
		[Range(0, 100, ErrorMessage = "KDV oranı 0-100 arasında olmalıdır")]
		public decimal VarsayilanKdv { get; set; } = 20;

		[Display(Name = "Sayfa Başına Kayıt")]
		public int SayfaBasinaKayit { get; set; } = 25;

		[Display(Name = "Tema")]
		public string Tema { get; set; } = "light";
	}

}
