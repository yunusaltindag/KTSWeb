using System.ComponentModel.DataAnnotations;
using System.Diagnostics; // Activity için

namespace KTSWeb.Models.Entities
{
	public class Ayar
	{
		public int Id { get; set; }

		[Required]
		public string Anahtar { get; set; } // FirmaAdi, FirmaAdres, Logo, etc.

		public string Deger { get; set; }

		public string Aciklama { get; set; }

		public string Kategori { get; set; } // Firma, Sistem, Döviz, etc.

		public string Tip { get; set; } // text, number, file, boolean

		public DateTime GuncellemeTarihi { get; set; } = DateTime.Now;

		public bool Aktif { get; set; } = true;
	}

}
