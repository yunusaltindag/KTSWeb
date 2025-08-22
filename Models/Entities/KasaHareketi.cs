using System.ComponentModel.DataAnnotations;
using System.Diagnostics; // Activity için

namespace KTSWeb.Models.Entities
{
	public class KasaHareketi
	{
		public int Id { get; set; }

		[Required]
		public int KasaId { get; set; }

		public DateTime Tarih { get; set; } = DateTime.Now;

		[Required(ErrorMessage = "İşlem tipi zorunludur")]
		[StringLength(10)]
		public string IslemTipi { get; set; } // Gelir, Gider, Transfer

		[Required(ErrorMessage = "Açıklama zorunludur")]
		[StringLength(500)]
		public string Aciklama { get; set; }

		[Range(0.01, double.MaxValue, ErrorMessage = "Tutar sıfırdan büyük olmalıdır")]
		public decimal Tutar { get; set; }

		[StringLength(3)]
		public string ParaBirimi { get; set; } = "TRY";

		// Döviz kurları için
		public decimal DovizKuru { get; set; } = 1.00m;
		public decimal TutarTL { get; set; } // TL karşılığı

		[StringLength(50)]
		public string? ReferansNo { get; set; }

		[StringLength(100)]
		public string? BelgeNo { get; set; }

		// İlişkiler
		public int? CariId { get; set; }
		public int? SatisId { get; set; }
		public int? AlisId { get; set; }

		// Transfer işlemleri için
		public int? HedefKasaId { get; set; }
		public int? TransferGrupId { get; set; } // Aynı transfer işlemini gruplamak için

		[StringLength(200)]
		public string? Kategori { get; set; }

		public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

		public int? OlusturanKullaniciId { get; set; }

		// Navigation properties
		public virtual KasaTanim Kasa { get; set; }
		public virtual KasaTanim? HedefKasa { get; set; }
		public virtual Cari? Cari { get; set; }
	}
}
