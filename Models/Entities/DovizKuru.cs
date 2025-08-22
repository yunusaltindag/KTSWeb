using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.Entities
{
	public class DovizKuru
	{
		public int Id { get; set; }

		[Required]
		public string DovizKodu { get; set; } // USD, EUR, GBP

		[Required]
		public string DovizAdi { get; set; } // US DOLLAR, EURO, POUND STERLING

		[Required]
		public decimal AlisFiyati { get; set; }

		[Required]
		public decimal SatisFiyati { get; set; }

		[Required]
		public DateTime Tarih { get; set; }

		public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

		public bool Aktif { get; set; } = true;
	}
}
