using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.ViewModels
{
	public class StokFisiViewModel
	{
		public int Id { get; set; }

		[Required(ErrorMessage = "Fiş numarası zorunludur")]
		[Display(Name = "Fiş No")]
		public string FisNo { get; set; }

		[Required(ErrorMessage = "Fiş tipi seçilmelidir")]
		[Display(Name = "Fiş Tipi")]
		public string FisTuru { get; set; }

		[Required(ErrorMessage = "Tarih zorunludur")]
		[Display(Name = "Tarih")]
		[DataType(DataType.Date)]
		public DateTime FisTarihi { get; set; } = DateTime.Now;

		[Required(ErrorMessage = "Depo seçilmelidir")]
		[Display(Name = "Depo")]
		public int DepoId { get; set; }

		[Display(Name = "Cari")]
		public int? CariId { get; set; }

		[Display(Name = "Belge No")]
		[StringLength(100)]
		public string? BelgeNo { get; set; }

		[Display(Name = "Referans No")]
		[StringLength(100)]
		public string? ReferansNo { get; set; }

		[Display(Name = "Açıklama")]
		[StringLength(500)]
		public string? Aciklama { get; set; }

		[Display(Name = "Para Birimi")]
		public string ParaBirimi { get; set; } = "TRY";

		[Display(Name = "Durum")]
		public string Durum { get; set; } = "Taslak";

		// Özet bilgiler
		public int ToplamKalem { get; set; }
		public decimal ToplamMiktar { get; set; }
		public decimal ToplamTutar { get; set; }

		// Navigation
		public string? DepoAdi { get; set; }
		public string? CariUnvan { get; set; }

		// Detaylar
		public List<StokFisiDetayViewModel> Detaylar { get; set; } = new();
	}


	public class StokFisiDetayViewModel
	{
		public int Id { get; set; }
		public int StokFisiId { get; set; }

		[Required(ErrorMessage = "Stok seçilmelidir")]
		public int StokId { get; set; }

		[Required(ErrorMessage = "Miktar girilmelidir")]
		[Range(0.01, double.MaxValue, ErrorMessage = "Miktar sıfırdan büyük olmalıdır")]
		public decimal Miktar { get; set; }

		public string Birimi { get; set; } = "Adet";

		[Range(0, double.MaxValue, ErrorMessage = "Birim fiyat sıfır veya daha büyük olmalıdır")]
		public decimal BirimFiyat { get; set; } = 0;

		public decimal ToplamTutar { get; set; } = 0;

		[StringLength(200)]
		public string? Aciklama { get; set; }

		// Seri/Lot takibi
		[StringLength(50)]
		public string? SeriNo { get; set; }

		[StringLength(50)]
		public string? LotNo { get; set; }

		[DataType(DataType.Date)]
		public DateTime? SonKullanmaTarihi { get; set; }

		// Navigation
		public string? StokKodu { get; set; }
		public string? StokAdi { get; set; }
		public string? Barkod { get; set; }
	}
	public class StokFisiListViewModel
	{
		public int Id { get; set; }
		public string FisNo { get; set; }
		public string FisTipi { get; set; }
		public DateTime Tarih { get; set; }
		public string? KaynakDepoAdi { get; set; }
		public string? HedefDepoAdi { get; set; }
		public string? Aciklama { get; set; }
		public string Durum { get; set; }
		public int ToplamKalem { get; set; }
		public int ToplamMiktar { get; set; }
		public decimal ToplamTutar { get; set; }

		// CSS sınıfları
		public string DurumCss => Durum switch
		{
			"Onaylandı" => "badge bg-success",
			"Taslak" => "badge bg-warning",
			"İptal" => "badge bg-danger",
			_ => "badge bg-secondary"
		};

		public string FisTipiCss => FisTipi switch
		{
			"Giriş" => "text-success",
			"Çıkış" => "text-danger",
			"Transfer" => "text-info",
			"Sayım" => "text-warning",
			_ => "text-secondary"
		};
	}

	public class StokFisiRaporViewModel
	{
		[Required(ErrorMessage = "Başlangıç tarihi seçilmelidir")]
		[Display(Name = "Başlangıç Tarihi")]
		public DateTime BaslangicTarihi { get; set; } = DateTime.Now.AddDays(-30);

		[Required(ErrorMessage = "Bitiş tarihi seçilmelidir")]
		[Display(Name = "Bitiş Tarihi")]
		public DateTime BitisTarihi { get; set; } = DateTime.Now;

		[Display(Name = "Depo")]
		public int? DepoId { get; set; }

		[Display(Name = "Fiş Tipi")]
		public string? FisTipi { get; set; }

		[Display(Name = "Durum")]
		public string? Durum { get; set; }

		[Display(Name = "Rapor Tipi")]
		public string RaporTipi { get; set; } = "hareket-ozeti";

		public List<StokHareketRaporItem> HareketRaporu { get; set; } = new();
		public List<StokDurumRaporItem> StokDurumRaporu { get; set; } = new();
	}

	public class StokHareketRaporItem
	{
		public string FisNo { get; set; }
		public string FisTipi { get; set; }
		public DateTime Tarih { get; set; }
		public string StokKodu { get; set; }
		public string StokAdi { get; set; }
		public string KaynakDepo { get; set; }
		public string? HedefDepo { get; set; }
		public int Miktar { get; set; }
		public decimal BirimFiyat { get; set; }
		public decimal ToplamTutar { get; set; }
		public string Durum { get; set; }
	}

	public class StokDurumRaporItem
	{
		public string StokKodu { get; set; }
		public string StokAdi { get; set; }
		public string DepoAdi { get; set; }
		public int BaslangicMiktar { get; set; }
		public int GirisMiktari { get; set; }
		public int CikisMiktari { get; set; }
		public int KalanMiktar { get; set; }
		public decimal OrtalamaFiyat { get; set; }
		public decimal ToplamDeger { get; set; }
	}

	public class HizliStokFisiViewModel
	{
		[Required(ErrorMessage = "Fiş tipi seçilmelidir")]
		[Display(Name = "İşlem Tipi")]
		public string FisTipi { get; set; }

		[Required(ErrorMessage = "Depo seçilmelidir")]
		[Display(Name = "Depo")]
		public int DepoId { get; set; }

		[Display(Name = "Tarih")]
		public DateTime Tarih { get; set; } = DateTime.Now;

		[StringLength(500)]
		[Display(Name = "Açıklama")]
		public string? Aciklama { get; set; }

		public List<HizliStokDetayViewModel> Detaylar { get; set; } = new();
	}

	public class HizliStokDetayViewModel
	{
		[Required(ErrorMessage = "Stok kodu girilmelidir")]
		[Display(Name = "Stok Kodu/Barkod")]
		public string StokKodu { get; set; }

		[Required(ErrorMessage = "Miktar girilmelidir")]
		[Range(1, int.MaxValue, ErrorMessage = "Miktar pozitif olmalıdır")]
		[Display(Name = "Miktar")]
		public int Miktar { get; set; }

		[Display(Name = "Fiyat")]
		public decimal? Fiyat { get; set; }

		public int StokId { get; set; }
		public string? StokAdi { get; set; }
		public int MevcutMiktar { get; set; }
	}

	public class StokSayimViewModel : StokFisiViewModel
	{
		public List<StokSayimDetayViewModel> SayimDetaylari { get; set; } = new();
	}

	// Sayım detayları için ViewModel
	public class StokSayimDetayViewModel : StokFisiDetayViewModel
	{
		[Display(Name = "Mevcut Miktar")]
		public decimal MevcutMiktar { get; set; }

		[Required(ErrorMessage = "Sayılan miktar girilmelidir")]
		[Display(Name = "Sayılan Miktar")]
		public decimal SayilanMiktar { get; set; }

		[Display(Name = "Fark")]
		public decimal FarkMiktar => SayilanMiktar - MevcutMiktar;

		[Display(Name = "Fark Yüzdesi")]
		public decimal FarkYuzde => MevcutMiktar > 0 ? (FarkMiktar / MevcutMiktar) * 100 : 0;
	}



	public class StokTransferViewModel : StokFisiViewModel
	{
		[Required(ErrorMessage = "Kaynak depo seçilmelidir")]
		[Display(Name = "Kaynak Depo")]
		public int KaynakDepoId { get; set; }

		[Required(ErrorMessage = "Hedef depo seçilmelidir")]
		[Display(Name = "Hedef Depo")]
		public int HedefDepoId { get; set; }

		public string? KaynakDepoAdi { get; set; }
		public string? HedefDepoAdi { get; set; }

		// Custom validation
		public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
		{
			if (KaynakDepoId == HedefDepoId)
			{
				yield return new ValidationResult("Kaynak ve hedef depo aynı olamaz", new[] { nameof(HedefDepoId) });
			}
		}
	}
	public class StokTransferDetayViewModel
	{
		public int StokId { get; set; }
		public string StokKodu { get; set; }
		public string StokAdi { get; set; }
		public string Birimi { get; set; }
		public int KaynakMiktar { get; set; } // Kaynak depodaki miktar

		[Required(ErrorMessage = "Transfer miktarı girilmelidir")]
		[Range(1, int.MaxValue, ErrorMessage = "Transfer miktarı pozitif olmalıdır")]
		[Display(Name = "Transfer Miktarı")]
		public int TransferMiktari { get; set; }

		[StringLength(200)]
		[Display(Name = "Açıklama")]
		public string? Aciklama { get; set; }

		public bool Secili { get; set; } = true;

		// Validation helper
		public bool IsValidTransfer => TransferMiktari > 0 && TransferMiktari <= KaynakMiktar;
	}
}