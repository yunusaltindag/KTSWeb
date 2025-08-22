using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.ViewModels
{
	public class StokViewModel
	{
		public int Id { get; set; }

		[Display(Name = "Stok Kodu")]
		[Required(ErrorMessage = "Stok kodu zorunludur")]
		public string StokKodu { get; set; }

		[Display(Name = "Stok Adı")]
		[Required(ErrorMessage = "Stok adı zorunludur")]
		public string StokAdi { get; set; }

		[Display(Name = "Barkod")]
		public string Barkod { get; set; }

		[Display(Name = "Kategori")]
		public int? KategoriId { get; set; }

		[Display(Name = "Marka")]
		public string Marka { get; set; }

		[Display(Name = "Model")]
		public string Model { get; set; }

		[Display(Name = "Birim")]
		public string Birimi { get; set; } = "Adet";

		[Display(Name = "Alış Fiyatı")]
		[Range(0, double.MaxValue, ErrorMessage = "Alış fiyatı 0'dan büyük olmalıdır")]
		public decimal AlisFiyati { get; set; }

		[Display(Name = "Satış Fiyatı")]
		[Range(0, double.MaxValue, ErrorMessage = "Satış fiyatı 0'dan büyük olmalıdır")]
		public decimal SatisFiyati { get; set; }

		[Display(Name = "KDV Oranı (%)")]
		[Range(0, 100, ErrorMessage = "KDV oranı 0-100 arasında olmalıdır")]
		public decimal KdvOrani { get; set; } = 20;

		[Display(Name = "Mevcut Miktar")]
		public int MevcutMiktar { get; set; }

		[Display(Name = "Minimum Stok")]
		public int MinimumStok { get; set; }

		[Display(Name = "Maksimum Stok")]
		public int MaksimumStok { get; set; }

		[Display(Name = "Raf Kodu")]
		public string RafKodu { get; set; }

		[Display(Name = "Ağırlık (kg)")]
		public decimal Agirlik { get; set; }

		[Display(Name = "Boyutlar")]
		public string Boyutlar { get; set; }

		[Display(Name = "Son Kullanma Tarihi")]
		public DateTime? SonKullanmaTarihi { get; set; }

		[Display(Name = "Seri No")]
		public string SeriNo { get; set; }

		[Display(Name = "Açıklama")]
		public string Aciklama { get; set; }

		[Display(Name = "Stok Resmi")]
		public IFormFile? ResimFile { get; set; }

		public string? MevcutResim { get; set; }

		[Display(Name = "Stok Takibi")]
		public bool TakipEt { get; set; } = true;

		[Display(Name = "Aktif")]
		public bool Aktif { get; set; } = true;

		// Hesaplanan alanlar
		public decimal KarOrani => AlisFiyati > 0 ? ((SatisFiyati - AlisFiyati) / AlisFiyati) * 100 : 0;
		public decimal ToplamDeger => MevcutMiktar * SatisFiyati;
		public string StokDurumu => MevcutMiktar <= MinimumStok ? "Kritik" :
								   MevcutMiktar >= MaksimumStok ? "Fazla" : "Normal";
	}

	public class TopluStokViewModel
	{
		public List<int> SecilenStoklar { get; set; } = new();
		public string Islem { get; set; } // "fiyat-guncelle", "kategori-degistir", "sil"
		public decimal? YeniAlisFiyati { get; set; }
		public decimal? YeniSatisFiyati { get; set; }
		public int? YeniKategoriId { get; set; }
		public decimal? FiyatArtisOrani { get; set; }
		public bool? AktifDurum { get; set; }
	}
}
