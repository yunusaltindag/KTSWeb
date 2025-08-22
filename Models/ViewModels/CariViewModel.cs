using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.ViewModels
{
	public class CariViewModel
	{
		public int Id { get; set; }

		[Display(Name = "Cari Kodu")]
		public string CariKodu { get; set; }

		[Required(ErrorMessage = "Cari adı zorunludur")]
		[Display(Name = "Cari Adı")]
		public string CariAdi { get; set; }

		[Required(ErrorMessage = "Cari tipi seçilmelidir")]
		[Display(Name = "Cari Tipi")]
		public string CariTipi { get; set; }

		[Display(Name = "Vergi/TC No")]
		[StringLength(11, ErrorMessage = "Vergi/TC numarası en fazla 11 haneli olabilir")]
		public string VergiNo { get; set; }

		[Display(Name = "Telefon")]
		[Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz")]
		public string Telefon { get; set; }

		[Display(Name = "E-posta")]
		[EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz")]
		public string Email { get; set; }

		[Display(Name = "Adres")]
		public string Adres { get; set; }

		[Display(Name = "Bakiye")]
		[Range(-999999999, 999999999, ErrorMessage = "Geçerli bir bakiye giriniz")]
		public decimal Bakiye { get; set; }

		[Display(Name = "Kredi Limiti")]
		[Range(0, 999999999, ErrorMessage = "Kredi limiti pozitif olmalıdır")]
		public decimal KrediLimiti { get; set; }

		[Display(Name = "Aktif")]
		public bool Aktif { get; set; } = true;

		// Ek özellikler
		public int ToplamSatis { get; set; }
		public decimal ToplamTutar { get; set; }
		public DateTime SonIslemTarihi { get; set; }
	}

	public class CariSearchViewModel
	{
		public string Search { get; set; }
		public string CariTipi { get; set; }
		public string BakiyeDurumu { get; set; }
		public int Page { get; set; } = 1;
		public int PageSize { get; set; } = 50;
	}

}
