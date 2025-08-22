using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.Entities
{
	public class Stok
	{
		public int Id { get; set; }

		[Required(ErrorMessage = "Stok kodu zorunludur")]
		public string StokKodu { get; set; }

		[Required(ErrorMessage = "Stok adı zorunludur")]
		public string StokAdi { get; set; }

		public string Barkod { get; set; }

		public string Birimi { get; set; } = "Adet";

		public decimal AlisFiyati { get; set; }

		public decimal SatisFiyati { get; set; }

		public decimal KdvOrani { get; set; } = 20;

		public int MevcutMiktar { get; set; }

		public int MinimumStok { get; set; }

		public int MaksimumStok { get; set; }

		public string Aciklama { get; set; }

		// Yeni alanlar
		public int? KategoriId { get; set; }

		public string StokResmi { get; set; } // Resim yolu

		public string Marka { get; set; }

		public string Model { get; set; }

		public string RafKodu { get; set; }

		public decimal Agirlik { get; set; }

		public string Boyutlar { get; set; } // "20x30x40 cm" formatında

		public DateTime? SonKullanmaTarihi { get; set; }

		public string SeriNo { get; set; }

		public bool TakipEt { get; set; } = true; // Stok takibi yapılsın mı

		public bool Aktif { get; set; } = true;

		public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

		public DateTime? GuncellemeTarihi { get; set; }

		// Navigation properties
		public virtual StokKategori Kategori { get; set; }
	}
}
