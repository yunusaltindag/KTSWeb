using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.ViewModels
{

	public class DepoViewModel
	{
		public int Id { get; set; }

		[Required(ErrorMessage = "Depo kodu zorunludur")]
		[Display(Name = "Depo Kodu")]
		[StringLength(20)]
		public string DepoKodu { get; set; }

		[Required(ErrorMessage = "Depo adı zorunludur")]
		[Display(Name = "Depo Adı")]
		[StringLength(100)]
		public string DepoAdi { get; set; }

		[Display(Name = "Adres")]
		[StringLength(500)]
		public string? Adres { get; set; }

		[Display(Name = "Telefon")]
		[StringLength(50)]
		[Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz")]
		public string? Telefon { get; set; }

		[Display(Name = "Sorumlu")]
		[StringLength(100)]
		public string? Sorumlu { get; set; }

		[Display(Name = "Açıklama")]
		[StringLength(500)]
		public string? Aciklama { get; set; }

		[Display(Name = "Aktif")]
		public bool Aktif { get; set; } = true;

		public DateTime OlusturmaTarihi { get; set; }
	}

	// Depo detay görünümü için
	public class DepoDetayViewModel : DepoViewModel
	{
		public List<StokDepoViewModel> StokListesi { get; set; } = new();
		public int ToplamStokCesidi { get; set; }
		public decimal ToplamStokDegeri { get; set; }
		public List<StokHareketViewModel> SonHareketler { get; set; } = new();
	}

	// Depo stok durumu için
	public class StokDepoViewModel
	{
		public int StokId { get; set; }
		public string? StokKodu { get; set; }
		public string? StokAdi { get; set; }
		public decimal Miktar { get; set; }
		public decimal MinimumStok { get; set; }
		public decimal MaksimumStok { get; set; }
		public string? RafKodu { get; set; }
		public DateTime? SonHareketTarihi { get; set; }

		// Hesaplanan alanlar
		public bool MinimumStokUyarisi => Miktar <= MinimumStok;
		public bool MaksimumStokUyarisi => Miktar >= MaksimumStok;
		public string DurumRengi => MinimumStokUyarisi ? "danger" : (MaksimumStokUyarisi ? "warning" : "success");
	}

	// Stok hareket görünümü için
	public class StokHareketViewModel
	{
		public int Id { get; set; }
		public DateTime Tarih { get; set; }
		public string HareketTuru { get; set; }
		public string? StokKodu { get; set; }
		public string? StokAdi { get; set; }
		public decimal Miktar { get; set; }
		public decimal OncekiMiktar { get; set; }
		public decimal SonrakiMiktar { get; set; }
		public string? BelgeNo { get; set; }
		public string? Aciklama { get; set; }

		// Görünüm için yardımcı
		public string HareketYonu => HareketTuru == "Giriş" ? "+" : "-";
		public string HareketRengi => HareketTuru == "Giriş" ? "success" : "danger";
	}

	public class StokFisiOzetViewModel
	{
		public int Id { get; set; }
		public string FisNo { get; set; }
		public string FisTipi { get; set; }
		public DateTime Tarih { get; set; }
		public string Aciklama { get; set; }
		public string Durum { get; set; }
		public int ToplamKalem { get; set; }
		public int ToplamMiktar { get; set; }
	}

	public class DepoTransferViewModel
	{
		[Required(ErrorMessage = "Kaynak depo seçilmelidir")]
		[Display(Name = "Kaynak Depo")]
		public int KaynakDepoId { get; set; }

		[Required(ErrorMessage = "Hedef depo seçilmelidir")]
		[Display(Name = "Hedef Depo")]
		public int HedefDepoId { get; set; }

		[Display(Name = "Transfer Tarihi")]
		public DateTime TransferTarihi { get; set; } = DateTime.Now;

		[StringLength(500)]
		[Display(Name = "Açıklama")]
		public string? Aciklama { get; set; }

		public List<TransferDetayViewModel> Detaylar { get; set; } = new();
	}

	public class TransferDetayViewModel
	{
		[Required(ErrorMessage = "Stok seçilmelidir")]
		public int StokId { get; set; }

		public string? StokKodu { get; set; }
		public string? StokAdi { get; set; }
		public int MevcutMiktar { get; set; } // Kaynak depodaki mevcut miktar

		[Required(ErrorMessage = "Transfer miktarı girilmelidir")]
		[Range(1, int.MaxValue, ErrorMessage = "Transfer miktarı pozitif olmalıdır")]
		[Display(Name = "Transfer Miktarı")]
		public int TransferMiktari { get; set; }

		[StringLength(200)]
		[Display(Name = "Açıklama")]
		public string? Aciklama { get; set; }
	}

	public class DepoRaporViewModel
	{
		public DateTime BaslangicTarihi { get; set; } = DateTime.Now.AddDays(-30);
		public DateTime BitisTarihi { get; set; } = DateTime.Now;
		public int? DepoId { get; set; }
		public string? RaporTipi { get; set; } = "stok-durumu";

		public List<DepoStokRaporItem> StokDurumuRaporu { get; set; } = new();
		public List<DepoHareketRaporItem> HareketRaporu { get; set; } = new();
	}

	public class DepoStokRaporItem
	{
		public string DepoAdi { get; set; }
		public string StokKodu { get; set; }
		public string StokAdi { get; set; }
		public int Miktar { get; set; }
		public decimal BirimFiyat { get; set; }
		public decimal ToplamDeger { get; set; }
		public string? RafKodu { get; set; }
		public DateTime SonHareketTarihi { get; set; }
	}

	public class DepoHareketRaporItem
	{
		public DateTime Tarih { get; set; }
		public string FisNo { get; set; }
		public string FisTipi { get; set; }
		public string StokKodu { get; set; }
		public string StokAdi { get; set; }
		public string DepoAdi { get; set; }
		public int Miktar { get; set; }
		public string Aciklama { get; set; }
	}

	public class DepoSearchViewModel
	{
		public string? Search { get; set; }
		public bool? AktifDurum { get; set; }
		public int Page { get; set; } = 1;
		public int PageSize { get; set; } = 50;
	}
}
