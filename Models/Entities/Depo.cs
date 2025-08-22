using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.Entities
{
	public class Depo
	{
		public int Id { get; set; }

		[Required(ErrorMessage = "Depo kodu zorunludur")]
		[StringLength(20, ErrorMessage = "Depo kodu en fazla 20 karakter olabilir")]
		public string DepoKodu { get; set; }

		[Required(ErrorMessage = "Depo adı zorunludur")]
		[StringLength(100, ErrorMessage = "Depo adı en fazla 100 karakter olabilir")]
		public string DepoAdi { get; set; }

		[StringLength(500)]
		public string? Adres { get; set; }

		[StringLength(15)]
		public string? Telefon { get; set; }

		[StringLength(100)]
		public string? Sorumlu { get; set; }

		[StringLength(500)]
		public string? Aciklama { get; set; }

		public bool Aktif { get; set; } = true;

		public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

		public DateTime? GuncellemeTarihi { get; set; }

		// Navigation properties
		public virtual ICollection<StokFisi> KaynakFisleri { get; set; }
		public virtual ICollection<StokFisi> HedefFisleri { get; set; }
		public virtual ICollection<StokDepo> StokDepoları { get; set; }
	}

	// Stok-Depo ilişki tablosu - her stokun her depodaki miktarını tutar
	public class StokDepo
	{
		public int Id { get; set; }

		[Required]
		public int StokId { get; set; }

		[Required]
		public int DepoId { get; set; }

		public int Miktar { get; set; } = 0;

		public int? MinimumStok { get; set; }

		public int? MaksimumStok { get; set; }

		[StringLength(50)]
		public string? RafKodu { get; set; }

		public DateTime SonHareketTarihi { get; set; } = DateTime.Now;

		// Navigation properties
		public virtual Stok Stok { get; set; }
		public virtual Depo Depo { get; set; }
	}
}
