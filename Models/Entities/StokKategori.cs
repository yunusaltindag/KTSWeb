using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.Entities
{
	public class StokKategori
	{
		public int Id { get; set; }

		[Required(ErrorMessage = "Kategori adı zorunludur")]
		public string KategoriAdi { get; set; }

		public string KategoriKodu { get; set; }

		public string Aciklama { get; set; }

		public string Renk { get; set; } = "#3B82F6"; // Varsayılan mavi

		public string Ikon { get; set; } = "bi-box"; // Bootstrap icon

		public int? UstKategoriId { get; set; } // Alt kategori desteği

		public bool Aktif { get; set; } = true;

		public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

		// Navigation property
		public virtual StokKategori UstKategori { get; set; }
		public virtual ICollection<StokKategori> AltKategoriler { get; set; }
		public virtual ICollection<Stok> Stoklar { get; set; }
	}

}
