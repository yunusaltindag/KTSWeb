using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.ViewModels
{
	public class KasaTransferViewModel
	{
		[Required(ErrorMessage = "Kaynak kasa seçiniz")]
		public int KaynakKasaId { get; set; }

		[Required(ErrorMessage = "Hedef kasa seçiniz")]
		public int HedefKasaId { get; set; }

		[Required(ErrorMessage = "Tutar giriniz")]
		[Range(0.01, double.MaxValue, ErrorMessage = "Tutar sıfırdan büyük olmalıdır")]
		public decimal Tutar { get; set; }

		[Required(ErrorMessage = "Açıklama giriniz")]
		[StringLength(500)]
		public string Aciklama { get; set; }

		public DateTime Tarih { get; set; } = DateTime.Now;

		[StringLength(50)]
		public string? ReferansNo { get; set; }

		// Display için
		public string? KaynakKasaAdi { get; set; }
		public string? HedefKasaAdi { get; set; }
		public string? KaynakParaBirimi { get; set; }
		public string? HedefParaBirimi { get; set; }
	}

	// Kasa Bakiye Özet Model
	public class KasaBakiyeOzet
	{
		public int KasaId { get; set; }
		public string KasaAdi { get; set; }
		public string ParaBirimi { get; set; }
		public decimal MevcutBakiye { get; set; }
		public decimal TutarTL { get; set; } // TL karşılığı
		public string KasaTuru { get; set; }
		public decimal BugunGelir { get; set; }
		public decimal BugunGider { get; set; }
		public decimal BugunNet { get; set; }
	}

}
