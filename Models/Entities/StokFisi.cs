using KTSWeb.Models.Entities;
using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.Entities
{
	public class StokFisi
	{
		public int Id { get; set; }

		[Required(ErrorMessage = "Fiş numarası zorunludur")]
		[StringLength(50)]
		public string FisNo { get; set; }

		[Required(ErrorMessage = "Fiş tipi seçilmelidir")]
		[StringLength(20)]
		public string FisTipi { get; set; } // Giriş, Çıkış, Transfer, Sayım, Düzeltme

		[Required]
		public DateTime Tarih { get; set; } = DateTime.Now;

		[Required(ErrorMessage = "Kaynak depo seçilmelidir")]
		public int KaynakDepoId { get; set; }

		public int? HedefDepoId { get; set; } // Transfer işlemleri için

		[StringLength(500)]
		public string? Aciklama { get; set; }

		[StringLength(100)]
		public string? BelgeNo { get; set; }

		[StringLength(100)]
		public string? ReferansNo { get; set; }

		[StringLength(20)]
		public string Durum { get; set; } = "Taslak"; // Taslak, Onaylandı, İptal

		public DateTime? OnayTarihi { get; set; }

		public int? OnaylayanKullaniciId { get; set; }

		public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

		public int? OlusturanKullaniciId { get; set; }

		public DateTime? GuncellemeTarihi { get; set; }

		// Özet bilgiler
		public int ToplamKalem { get; set; }
		public decimal ToplamMiktar { get; set; }
		public decimal ToplamTutar { get; set; }

		// Navigation properties
		public virtual Depo KaynakDepo { get; set; }
		public virtual Depo? HedefDepo { get; set; }
		public virtual ICollection<StokFisiDetay> Detaylar { get; set; } = new List<StokFisiDetay>();
	}

	public class StokFisiDetay
	{
		public int Id { get; set; }

		[Required]
		public int StokFisiId { get; set; }

		[Required]
		public int StokId { get; set; }

		[Required]
		[Range(0.01, double.MaxValue, ErrorMessage = "Miktar sıfırdan büyük olmalıdır")]
		public decimal Miktar { get; set; }

		[StringLength(10)]
		public string Birimi { get; set; } = "Adet";

		public decimal BirimFiyat { get; set; } = 0;

		public decimal ToplamTutar { get; set; } = 0;

		[StringLength(200)]
		public string? Aciklama { get; set; }

		// Sayım fişi için
		public decimal? SayilanMiktar { get; set; }
		public decimal? FarkMiktar { get; set; }

		// Seri/Lot takibi için
		[StringLength(50)]
		public string? SeriNo { get; set; }

		[StringLength(50)]
		public string? LotNo { get; set; }

		public DateTime? SonKullanmaTarihi { get; set; }

		// Navigation properties
		public virtual StokFisi StokFisi { get; set; }
		public virtual Stok Stok { get; set; }
	}   // Stok fiş tiplerini enum olarak da tanımlayabiliriz
	public static class StokFisiSabitleri
	{
		public static readonly List<string> FisTurleri = new()
		{
			"Giriş",
			"Çıkış",
			"Transfer",
			"Sayım",
			"Düzeltme"
		};

		public static readonly List<string> Durumlar = new()
		{
			"Taslak",
			"Onaylandı",
			"İptal"
		};
	}
}

	public static class StokFisDurumlari
	{
		public const string Taslak = "Taslak";
		public const string Onaylandi = "Onaylandı";
		public const string Iptal = "İptal";

		public static List<string> GetAll()
		{
			return new List<string> { Taslak, Onaylandi, Iptal };
		}
	}


	public class StokDepoHareketi
	{
		public int Id { get; set; }

		[Required]
		public int StokId { get; set; }

		[Required]
		public int DepoId { get; set; }

		public DateTime HareketTarihi { get; set; } = DateTime.Now;

		[Required]
		[StringLength(20)]
		public string HareketTuru { get; set; } // Giriş, Çıkış, Transfer-Giriş, Transfer-Çıkış

		[Required]
		public decimal Miktar { get; set; }

		public decimal OncekiMiktar { get; set; } = 0;

		public decimal YeniMiktar { get; set; } = 0;

		public decimal BirimFiyat { get; set; } = 0;

		[StringLength(3)]
		public string ParaBirimi { get; set; } = "TRY";

		[Required]
		[StringLength(20)]
		public string KaynakTuru { get; set; } // StokFisi, Satis, Alis, Manuel

		public int KaynakId { get; set; } // İlgili kaynak ID'si

		[StringLength(500)]
		public string? Aciklama { get; set; }

		[StringLength(50)]
		public string? ReferansNo { get; set; }

		[StringLength(50)]
		public string? SeriNo { get; set; }

		[StringLength(50)]
		public string? LotNo { get; set; }

		public int OlusturanKullaniciId { get; set; }

		// Navigation properties
		public virtual Stok Stok { get; set; }
		public virtual Depo Depo { get; set; }
	}

	// Stok Sayım Şablonu
	public class StokSayimSablonu
	{
		public int Id { get; set; }

		[Required]
		[StringLength(100)]
		public string SablonAdi { get; set; }

		public int DepoId { get; set; }

		[StringLength(500)]
		public string? KriterFiltresi { get; set; } // JSON format (kategori, marka vs.)

		public bool TumStoklar { get; set; } = false;

		public bool AktifStoklar { get; set; } = true;

		public bool SifirStokluDahil { get; set; } = false;

		public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

		public int OlusturanKullaniciId { get; set; }

		// Navigation properties
		public virtual Depo Depo { get; set; }
	}

	// Depo Stok Durumu (Anlık stok durumu için view)
	public class DepoStokDurumu
	{
		public int StokId { get; set; }
		public int DepoId { get; set; }
		public string StokKodu { get; set; }
		public string StokAdi { get; set; }
		public string DepoAdi { get; set; }
		public decimal MevcutMiktar { get; set; }
		public decimal MinimumStok { get; set; }
		public decimal MaksimumStok { get; set; }
		public string Birimi { get; set; }
		public decimal SonAlisFiyati { get; set; }
		public decimal SonSatisFiyati { get; set; }
		public DateTime? SonHareketTarihi { get; set; }
		public bool KritikSeviyede => MevcutMiktar <= MinimumStok;
	}
}
