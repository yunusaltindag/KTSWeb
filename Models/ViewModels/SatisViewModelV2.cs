using KTSWeb.Models.Entities;

namespace KTSWeb.Models.ViewModels
{
	public class SatisViewModelV2
	{
		public int Id { get; set; }
		public string SatisNo { get; set; }
		public DateTime SatisTarihi { get; set; } = DateTime.Now;
		public int CariId { get; set; }
		public string? CariAdi { get; set; }
		public string SatisTipi { get; set; } = "Perakende";

		// Para birimi seçimi
		public string ParaBirimi { get; set; } = "TRY";
		public decimal DovizKuru { get; set; } = 1.00m;
		public List<ParaBirimi> AvailableParaBirimleri { get; set; } = new();

		public decimal AraToplam { get; set; }
		public decimal KdvToplami { get; set; }
		public decimal GenelToplam { get; set; }
		public decimal OdenenTutar { get; set; }
		public decimal KalanTutar { get; set; }

		// TL karşılığı gösterim için
		public decimal GenelToplamTL { get; set; }

		public string OdemeTipi { get; set; } = "Nakit";
		public int? KasaId { get; set; }
		public string? KasaAdi { get; set; }
		public List<KasaTanim> AvailableKasalar { get; set; } = new();

		public string? Aciklama { get; set; }
		public bool FaturaKesildi { get; set; }
		public string Durumu { get; set; } = "Tamamlandı";

		public List<SatisDetayViewModelV2> SatisDetaylari { get; set; } = new();
		public List<Depo> AvailableDepolar { get; set; } = new();
		public List<Cari> AvailableCariler { get; set; } = new();
	}

	public class SatisDetayViewModelV2
	{
		public int Id { get; set; }
		public int StokId { get; set; }
		public string StokKodu { get; set; }
		public string StokAdi { get; set; }
		public int DepoId { get; set; }
		public string DepoAdi { get; set; }
		public decimal Miktar { get; set; }
		public string Birimi { get; set; }
		public decimal BirimFiyat { get; set; }
		public decimal KdvOrani { get; set; }
		public decimal IndirimOrani { get; set; }
		public decimal IndirimTutari { get; set; }
		public decimal Tutar { get; set; }
		public decimal KdvTutari { get; set; }
		public decimal ToplamTutar { get; set; }
		public string? Aciklama { get; set; }
		public string? SeriNo { get; set; }
		public string? LotNo { get; set; }
		public decimal MevcutStok { get; set; } // İlgili depodaki mevcut stok
		public int Sira { get; set; }
	}

	// Para Birimi Seçim ViewModel'i
	public class ParaBirimiSecimViewModel
	{
		public string SecilenParaBirimi { get; set; } = "TRY";
		public decimal DovizKuru { get; set; } = 1.00m;
		public List<ParaBirimiItemViewModel> ParaBirimleri { get; set; } = new();
	}

	public class ParaBirimiItemViewModel
	{
		public string Kod { get; set; }
		public string Ad { get; set; }
		public string Sembol { get; set; }
		public decimal Kur { get; set; }
		public bool Aktif { get; set; }
	}

	// Çoklu Para Birimi Dashboard
	public class CokluParaBirimiDashboard
	{
		public List<CokluParaBirimiRaporu> ParaBirimiRaporlari { get; set; } = new();
		public decimal ToplamVarlikTL { get; set; }
		public decimal ToplamBorcTL { get; set; }
		public decimal NetDurumTL { get; set; }
		public DateTime SonGuncelleme { get; set; }
	}
}
