using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.Entities
{
	public class StokHareketi
	{
		public int Id { get; set; }

		[Required]
		public int StokId { get; set; }

		[Required]
		public int DepoId { get; set; }

		public DateTime Tarih { get; set; } = DateTime.Now;

		[Required]
		[StringLength(20)]
		public string HareketTipi { get; set; } // "Giriş", "Çıkış", "Transfer-Giriş", "Transfer-Çıkış", "Sayım"

		[Range(0.01, double.MaxValue)]
		public decimal Miktar { get; set; }

		[Range(0, double.MaxValue)]
		public decimal BirimFiyat { get; set; } = 0;

		[StringLength(50)]
		public string? BelgeNo { get; set; }

		[StringLength(500)]
		public string? Aciklama { get; set; }

		// İlişkiler
		public int? StokFisiId { get; set; }
		public int? CariId { get; set; }
		public int? SatisId { get; set; }
		public int? AlisId { get; set; }

		// Transfer için
		public int? HedefDepoId { get; set; }
		public int? TransferGrupId { get; set; }

		public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
		public int? OlusturanKullaniciId { get; set; }

		// Navigation Properties
		public virtual Stok Stok { get; set; }
		public virtual Depo Depo { get; set; }
		public virtual Depo? HedefDepo { get; set; }
		public virtual StokFisi? StokFisi { get; set; }
		public virtual Cari? Cari { get; set; }
	}

}
