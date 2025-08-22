using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.Entities
{
	public class KasaTanim
	{
		public int Id { get; set; }

		[Required(ErrorMessage = "Kasa adı zorunludur")]
		[StringLength(100, ErrorMessage = "Kasa adı en fazla 100 karakter olabilir")]
		public string KasaAdi { get; set; }

		[Required(ErrorMessage = "Para birimi zorunludur")]
		[StringLength(3, ErrorMessage = "Para birimi kodu 3 karakter olmalıdır")]
		public string ParaBirimi { get; set; } = "TRY"; // TRY, USD, EUR vb.

		[StringLength(20)]
		public string KasaKodu { get; set; }

		public decimal BaslangicBakiyesi { get; set; } = 0;

		public decimal MevcutBakiye { get; set; } = 0;

		[StringLength(10)]
		public string KasaTuru { get; set; } = "Nakit"; // Nakit, Banka, Kredi Kartı

		[StringLength(50)]
		public string? BankaAdi { get; set; }

		[StringLength(30)]
		public string? HesapNo { get; set; }

		[StringLength(30)]
		public string? IBAN { get; set; }

		[StringLength(500)]
		public string? Aciklama { get; set; }

		public bool Aktif { get; set; } = true;

		public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

		public DateTime? GuncellemeTarihi { get; set; }

		// Navigation properties
		public virtual ICollection<KasaHareketi> KasaHareketleri { get; set; } = new List<KasaHareketi>();
	}
}
