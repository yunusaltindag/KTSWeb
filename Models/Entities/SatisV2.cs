using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.Entities
{
	public class SatisV2
	{
		public int Id { get; set; }

		[Required]
		[StringLength(20)]
		public string SatisNo { get; set; }

		public DateTime SatisTarihi { get; set; } = DateTime.Now;

		[Required]
		public int CariId { get; set; }

		[StringLength(20)]
		public string SatisTipi { get; set; } = "Perakende"; // Perakende, Toptan, Taksitli

		// Para birimi bilgileri
		[Required]
		[StringLength(3)]
		public string ParaBirimi { get; set; } = "TRY";

		public decimal DovizKuru { get; set; } = 1.00m;

		// Orijinal para birimi cinsinden tutarlar
		public decimal AraToplam { get; set; }
		public decimal KdvToplami { get; set; }
		public decimal GenelToplam { get; set; }
		public decimal OdenenTutar { get; set; }
		public decimal KalanTutar { get; set; }

		// TL karşılığı tutarlar (raporlama için)
		public decimal AraToplamTL { get; set; }
		public decimal KdvToplamiTL { get; set; }
		public decimal GenelToplamTL { get; set; }
		public decimal OdenenTutarTL { get; set; }
		public decimal KalanTutarTL { get; set; }

		[StringLength(20)]
		public string OdemeTipi { get; set; } = "Nakit"; // Nakit, Kredi Kartı, Çek, Senet, Havale

		public int? KasaId { get; set; } // Hangi kasaya girildiği

		[StringLength(500)]
		public string? Aciklama { get; set; }

		public bool FaturaKesildi { get; set; } = false;

		[StringLength(20)]
		public string Durumu { get; set; } = "Tamamlandı"; // Taslak, Tamamlandı, İptal

		public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

		public DateTime? GuncellemeTarihi { get; set; }

		public int OlusturanKullaniciId { get; set; }

		// Navigation properties
		public virtual Cari Cari { get; set; }
		public virtual KasaTanim? Kasa { get; set; }
		public virtual ICollection<SatisDetayV2> SatisDetaylari { get; set; } = new List<SatisDetayV2>();
	}

	// Güncellenmiş Satış Detay Modeli
	public class SatisDetayV2
	{
		public int Id { get; set; }

		[Required]
		public int SatisId { get; set; }

		[Required]
		public int StokId { get; set; }

		[Required]
		public int DepoId { get; set; } // Hangi depodan çıktığı

		[Range(0.01, double.MaxValue)]
		public decimal Miktar { get; set; }

		[StringLength(10)]
		public string Birimi { get; set; } = "Adet";

		// Orijinal para birimi cinsinden fiyatlar
		public decimal BirimFiyat { get; set; }
		public decimal KdvOrani { get; set; }
		public decimal Tutar { get; set; }
		public decimal KdvTutari { get; set; }
		public decimal ToplamTutar { get; set; }

		// TL karşılığı (raporlama için)
		public decimal BirimFiyatTL { get; set; }
		public decimal TutarTL { get; set; }
		public decimal KdvTutariTL { get; set; }
		public decimal ToplamTutarTL { get; set; }

		// İndirim bilgileri
		public decimal IndirimOrani { get; set; } = 0;
		public decimal IndirimTutari { get; set; } = 0;

		[StringLength(200)]
		public string? Aciklama { get; set; }

		// Seri/Lot takibi
		[StringLength(50)]
		public string? SeriNo { get; set; }

		[StringLength(50)]
		public string? LotNo { get; set; }

		public int Sira { get; set; } = 1;

		// Navigation properties
		public virtual SatisV2 Satis { get; set; }
		public virtual Stok Stok { get; set; }
		public virtual Depo Depo { get; set; }
	}

	// Güncellenmiş Alış Modeli
	public class Alis
	{
		public int Id { get; set; }

		[Required]
		[StringLength(20)]
		public string AlisNo { get; set; }

		public DateTime AlisTarihi { get; set; } = DateTime.Now;

		[Required]
		public int CariId { get; set; } // Tedarikçi

		[Required]
		public int DepoId { get; set; } // Hangi depoya giriş yapıldığı

		// Para birimi bilgileri
		[Required]
		[StringLength(3)]
		public string ParaBirimi { get; set; } = "TRY";

		public decimal DovizKuru { get; set; } = 1.00m;

		// Orijinal para birimi cinsinden tutarlar
		public decimal AraToplam { get; set; }
		public decimal KdvToplami { get; set; }
		public decimal GenelToplam { get; set; }
		public decimal OdenenTutar { get; set; }
		public decimal KalanTutar { get; set; }

		// TL karşılığı tutarlar
		public decimal AraToplamTL { get; set; }
		public decimal KdvToplamiTL { get; set; }
		public decimal GenelToplamTL { get; set; }
		public decimal OdenenTutarTL { get; set; }
		public decimal KalanTutarTL { get; set; }

		[StringLength(50)]
		public string? FaturaNo { get; set; }

		public DateTime? FaturaTarihi { get; set; }

		[StringLength(20)]
		public string OdemeTipi { get; set; } = "Havale";

		public int? KasaId { get; set; }

		[StringLength(500)]
		public string? Aciklama { get; set; }

		[StringLength(20)]
		public string Durumu { get; set; } = "Tamamlandı";

		public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

		public DateTime? GuncellemeTarihi { get; set; }

		public int OlusturanKullaniciId { get; set; }

		// Navigation properties
		public virtual Cari Cari { get; set; }
		public virtual Depo Depo { get; set; }
		public virtual KasaTanim? Kasa { get; set; }
		public virtual ICollection<AlisDetay> AlisDetaylari { get; set; } = new List<AlisDetay>();
	}

	// Alış Detay Modeli
	public class AlisDetay
	{
		public int Id { get; set; }

		[Required]
		public int AlisId { get; set; }

		[Required]
		public int StokId { get; set; }

		[Range(0.01, double.MaxValue)]
		public decimal Miktar { get; set; }

		[StringLength(10)]
		public string Birimi { get; set; } = "Adet";

		// Orijinal para birimi cinsinden
		public decimal BirimFiyat { get; set; }
		public decimal KdvOrani { get; set; }
		public decimal Tutar { get; set; }
		public decimal KdvTutari { get; set; }
		public decimal ToplamTutar { get; set; }

		// TL karşılığı
		public decimal BirimFiyatTL { get; set; }
		public decimal TutarTL { get; set; }
		public decimal KdvTutariTL { get; set; }
		public decimal ToplamTutarTL { get; set; }

		// İndirim bilgileri
		public decimal IndirimOrani { get; set; } = 0;
		public decimal IndirimTutari { get; set; } = 0;

		[StringLength(200)]
		public string? Aciklama { get; set; }

		// Seri/Lot takibi
		[StringLength(50)]
		public string? SeriNo { get; set; }

		[StringLength(50)]
		public string? LotNo { get; set; }

		public DateTime? SonKullanmaTarihi { get; set; }

		public int Sira { get; set; } = 1;

		// Navigation properties
		public virtual Alis Alis { get; set; }
		public virtual Stok Stok { get; set; }
	}

	public class CariHareket
	{
		public int Id { get; set; }

		[Required]
		public int CariId { get; set; }

		public DateTime HareketTarihi { get; set; } = DateTime.Now;

		[Required]
		[StringLength(20)]
		public string HareketTuru { get; set; } // Satış, Alış, Tahsilat, Ödeme, Açılış

		[Required]
		[StringLength(500)]
		public string Aciklama { get; set; }

		// Para birimi bilgileri
		[Required]
		[StringLength(3)]
		public string ParaBirimi { get; set; } = "TRY";

		public decimal DovizKuru { get; set; } = 1.00m;

		// Orijinal para birimi cinsinden
		public decimal BorcTutari { get; set; } = 0;
		public decimal AlacakTutari { get; set; } = 0;
		public decimal Bakiye { get; set; } = 0;

		// TL karşılığı
		public decimal BorcTutariTL { get; set; } = 0;
		public decimal AlacakTutariTL { get; set; } = 0;
		public decimal BakiyeTL { get; set; } = 0;

		[StringLength(50)]
		public string? BelgeNo { get; set; }

		[StringLength(20)]
		public string KaynakTuru { get; set; } // Satış, Alış, KasaHareketi, Manuel

		public int? KaynakId { get; set; }

		public int? KasaId { get; set; }

		public int OlusturanKullaniciId { get; set; }

		public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

		// Navigation properties
		public virtual Cari Cari { get; set; }
		public virtual KasaTanim? Kasa { get; set; }
	}

	// Çoklu Para Birimi Raporları için ViewModel
	public class CokluParaBirimiRaporu
	{
		public string ParaBirimi { get; set; }
		public decimal ToplamSatis { get; set; }
		public decimal ToplamAlis { get; set; }
		public decimal ToplamKasaBakiye { get; set; }
		public decimal ToplamCariBakiye { get; set; }
		public decimal DovizKuru { get; set; }
		public decimal ToplamSatisTL { get; set; }
		public decimal ToplamAlisTL { get; set; }
		public decimal ToplamKasaBakiyeTL { get; set; }
		public decimal ToplamCariBakiyeTL { get; set; }
	}
}
