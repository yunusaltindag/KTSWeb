namespace KTSWeb.Models.Entities
{
	public class Cari
	{
		public int Id { get; set; }
		public string? CariKodu { get; set; }
		public string CariAdi { get; set; }
		public string CariTipi { get; set; } // Müşteri, Tedarikçi, Her İkisi
		public string VergiNo { get; set; }
		public string Telefon { get; set; }
		public string Email { get; set; }
		public string Adres { get; set; }
		public decimal Bakiye { get; set; }
		public decimal KrediLimiti { get; set; }
		public bool Aktif { get; set; } = true;
		public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
		public string DovizTipi { get; set; } = "TRY"; // TRY, USD, EUR, GBP
		public decimal DovizBakiye { get; set; } // Orijinal döviz cinsinden bakiye
		public decimal TLBakiye { get; set; } // TL karşılığı bakiye

	}

}
