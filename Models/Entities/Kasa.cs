namespace KTSWeb.Models.Entities
{
	public class Kasa
	{
		public int Id { get; set; }
		public DateTime Tarih { get; set; }
		public string IslemTipi { get; set; } // Gelir, Gider
		public string Aciklama { get; set; }
		public decimal Tutar { get; set; }
		public string? ReferansNo { get; set; }
		public int? CariId { get; set; }
		public int? SatisId { get; set; }
		public int? AlisId { get; set; }
		public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
	}
}
