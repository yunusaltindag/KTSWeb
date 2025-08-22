using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.Entities
{
	public class ParaBirimi
	{
		public int Id { get; set; }

		[Required]
		[StringLength(3)]
		public string Kod { get; set; } // TRY, USD, EUR

		[Required]
		[StringLength(50)]
		public string Ad { get; set; } // Türk Lirası, Amerikan Doları

		[StringLength(10)]
		public string Sembol { get; set; } // ₺, $, €

		public bool Aktif { get; set; } = true;

		public bool VarsayilanMi { get; set; } = false;

		public int Sira { get; set; } = 0;

		public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
	}
}
