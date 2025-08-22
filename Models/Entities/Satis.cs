namespace KTSWeb.Models.Entities
{
	public class Satis
	{
		public int Id { get; set; }
		public string SatisNo { get; set; }
		public DateTime SatisTarihi { get; set; }
		public int CariId { get; set; }
		public string SatisTipi { get; set; } // Perakende, Toptan, Taksitli
		public decimal AraToplam { get; set; }
		public decimal KdvToplami { get; set; }
		public decimal GenelToplam { get; set; }
		public decimal OdenenTutar { get; set; }
		public decimal KalanTutar { get; set; }
		public string OdemeTipi { get; set; } // Nakit, Kredi Kartı, Çek, Senet
		public string Aciklama { get; set; }
		public bool FaturaKesildi { get; set; }
		public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
	}
}
