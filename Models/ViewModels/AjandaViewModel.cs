using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.ViewModels
{
	public class AjandaViewModel
	{
		public int Id { get; set; }

		[Required(ErrorMessage = "Başlık zorunludur")]
		[StringLength(200, ErrorMessage = "Başlık en fazla 200 karakter olabilir")]
		[Display(Name = "Başlık")]
		public string Baslik { get; set; }

		[StringLength(1000, ErrorMessage = "Açıklama en fazla 1000 karakter olabilir")]
		[Display(Name = "Açıklama")]
		public string? Aciklama { get; set; }

		[Required(ErrorMessage = "Başlangıç tarihi zorunludur")]
		[Display(Name = "Başlangıç Tarihi")]
		public DateTime BaslangicTarihi { get; set; } = DateTime.Now;

		[Display(Name = "Bitiş Tarihi")]
		public DateTime? BitisTarihi { get; set; }

		[Display(Name = "Tam Gün")]
		public bool TamGunMu { get; set; }

		[Required(ErrorMessage = "Tür seçilmelidir")]
		[Display(Name = "Tür")]
		public string Turu { get; set; } = "Etkinlik";

		[Display(Name = "Durum")]
		public string Durumu { get; set; } = "Planlandı";

		[Display(Name = "Öncelik")]
		public string Onceligi { get; set; } = "Normal";

		[StringLength(200, ErrorMessage = "Konum en fazla 200 karakter olabilir")]
		[Display(Name = "Konum")]
		public string? Konum { get; set; }

		[Display(Name = "Renk")]
		public string Renk { get; set; } = "#007bff";

		[Display(Name = "Hatırlatıcı Var")]
		public bool HatirlaticiVarMi { get; set; }

		[Display(Name = "Hatırlatıcı (Dakika Önce)")]
		public int? HatirlaticiDakika { get; set; } = 15;

		[Display(Name = "Hatırlatıcı Türü")]
		public string? HatirlaticiTuru { get; set; } = "Email";

		[Display(Name = "Tekrar Eden")]
		public bool TekrarEdenMi { get; set; }

		[Display(Name = "Tekrar Türü")]
		public string? TekrarTuru { get; set; }

		[Display(Name = "Tekrar Bitiş")]
		public DateTime? TekrarBitis { get; set; }

		[StringLength(500, ErrorMessage = "Notlar en fazla 500 karakter olabilir")]
		[Display(Name = "Notlar")]
		public string? Notlar { get; set; }

		[Display(Name = "Tamamlanma Yüzdesi")]
		[Range(0, 100, ErrorMessage = "Tamamlanma yüzdesi 0-100 arasında olmalıdır")]
		public int TamamlanmaYuzdesi { get; set; }

		// Display Properties
		public DateTime OlusturmaTarihi { get; set; }
		public DateTime? GuncellemeTarihi { get; set; }
		public string? OlusturanKullanici { get; set; }

		// Hesaplanan özellikler
		public string KalanSure
		{
			get
			{
				if (BaslangicTarihi <= DateTime.Now)
					return "Başladı";

				var kalan = BaslangicTarihi - DateTime.Now;
				if (kalan.TotalDays > 1)
					return $"{(int)kalan.TotalDays} gün kaldı";
				else if (kalan.TotalHours > 1)
					return $"{(int)kalan.TotalHours} saat kaldı";
				else
					return $"{(int)kalan.TotalMinutes} dakika kaldı";
			}
		}

		public string DurumCss => Durumu switch
		{
			"Tamamlandı" => "success",
			"Devam Ediyor" => "warning",
			"İptal Edildi" => "danger",
			"Ertelendi" => "secondary",
			_ => "primary"
		};

		public string OncelikCss => Onceligi switch
		{
			"Acil" => "danger",
			"Yüksek" => "warning",
			"Normal" => "info",
			"Düşük" => "secondary",
			_ => "primary"
		};
	}

	public class AjandaListViewModel
	{
		public int Id { get; set; }
		public string Baslik { get; set; }
		public string? Aciklama { get; set; }
		public DateTime BaslangicTarihi { get; set; }
		public DateTime? BitisTarihi { get; set; }
		public bool TamGunMu { get; set; }
		public string Turu { get; set; }
		public string Durumu { get; set; }
		public string Onceligi { get; set; }
		public string? Konum { get; set; }
		public string Renk { get; set; }
		public int TamamlanmaYuzdesi { get; set; }
		public bool HatirlaticiVarMi { get; set; }

		public string TimeDisplay => TamGunMu ? "Tam Gün" :
			BitisTarihi.HasValue ?
				$"{BaslangicTarihi:HH:mm} - {BitisTarihi:HH:mm}" :
				BaslangicTarihi.ToString("HH:mm");
	}

	public class CalendarEventViewModel
	{
		public int Id { get; set; }
		public string Title { get; set; }
		public DateTime Start { get; set; }
		public DateTime? End { get; set; }
		public bool AllDay { get; set; }
		public string Color { get; set; }
		public string Type { get; set; }
		public string Status { get; set; }
		public string? Description { get; set; }
		public string? Location { get; set; }
		public string? Priority { get; set; }
	}

	public class AjandaSearchViewModel
	{
		[Display(Name = "Başlangıç Tarihi")]
		public DateTime? BaslangicTarihi { get; set; }

		[Display(Name = "Bitiş Tarihi")]
		public DateTime? BitisTarihi { get; set; }

		[Display(Name = "Tür")]
		public string? Turu { get; set; }

		[Display(Name = "Durum")]
		public string? Durumu { get; set; }

		[Display(Name = "Öncelik")]
		public string? Onceligi { get; set; }

		[Display(Name = "Arama")]
		public string? Search { get; set; }

		public int Page { get; set; } = 1;
		public int PageSize { get; set; } = 20;
	}

	public class GorevListViewModel
	{
		public int Id { get; set; }
		public string Baslik { get; set; }
		public string? Aciklama { get; set; }
		public DateTime BaslangicTarihi { get; set; }
		public DateTime? BitisTarihi { get; set; }
		public string Durumu { get; set; }
		public string Onceligi { get; set; }
		public int TamamlanmaYuzdesi { get; set; }
		public bool Gecmis => BitisTarihi.HasValue && BitisTarihi < DateTime.Now && Durumu != "Tamamlandı";
	}

	public class AjandaDashboardViewModel
	{
		public int BugunkuEtkinlikler { get; set; }
		public int BugunkuGorevler { get; set; }
		public int GecmisGorevler { get; set; }
		public int AktifGorevler { get; set; }
		public int TamamlananGorevler { get; set; }

		public List<AjandaListViewModel> BugunkuAjanda { get; set; } = new();
		public List<AjandaListViewModel> YaklasanEtkinlikler { get; set; } = new();
		public List<GorevListViewModel> OncelikliGorevler { get; set; } = new();
		public List<CalendarEventViewModel> TakvimEtkinlikleri { get; set; } = new();
	}

	public class HatirlaticiViewModel
	{
		public int Id { get; set; }
		public int AjandaId { get; set; }
		public string AjandaBaslik { get; set; }
		public DateTime HatirlatmaTarihi { get; set; }
		public string HatirlatmaTuru { get; set; }
		public string Mesaj { get; set; }
		public bool GonderildiMi { get; set; }
		public DateTime? GonderimTarihi { get; set; }
	}

	public class AjandaRaporViewModel
	{
		[Required(ErrorMessage = "Başlangıç tarihi zorunludur")]
		[Display(Name = "Başlangıç Tarihi")]
		public DateTime BaslangicTarihi { get; set; } = DateTime.Now.AddDays(-30);

		[Required(ErrorMessage = "Bitiş tarihi zorunludur")]
		[Display(Name = "Bitiş Tarihi")]
		public DateTime BitisTarihi { get; set; } = DateTime.Now;

		[Display(Name = "Rapor Tipi")]
		public string RaporTipi { get; set; } = "genel";

		// Rapor sonuçları
		public AjandaRaporSonucViewModel Sonuc { get; set; } = new();
	}

	public class AjandaRaporSonucViewModel
	{
		public int ToplamEtkinlik { get; set; }
		public int TamamlananEtkinlik { get; set; }
		public int IptalEdilenEtkinlik { get; set; }
		public int DevamEdenEtkinlik { get; set; }

		public int ToplamGorev { get; set; }
		public int TamamlananGorev { get; set; }
		public int GecmisGorev { get; set; }

		public decimal OrtalamaTamamlanmaOrani { get; set; }
		public int ToplamHatirlatici { get; set; }

		public List<TurBazindaIstatistik> TurIstatistikleri { get; set; } = new();
		public List<OncelikBazindaIstatistik> OncelikIstatistikleri { get; set; } = new();
		public List<GunlukAktivite> GunlukAktiviteler { get; set; } = new();
	}

	public class TurBazindaIstatistik
	{
		public string Tur { get; set; }
		public int Adet { get; set; }
		public decimal Yuzde { get; set; }
	}

	public class OncelikBazindaIstatistik
	{
		public string Oncelik { get; set; }
		public int Adet { get; set; }
		public decimal Yuzde { get; set; }
	}

	public class GunlukAktivite
	{
		public DateTime Tarih { get; set; }
		public int EtkinlikSayisi { get; set; }
		public int GorevSayisi { get; set; }
		public int TamamlananSayisi { get; set; }
	}

	public class HizliEtkinlikViewModel
	{
		[Required(ErrorMessage = "Başlık zorunludur")]
		[Display(Name = "Başlık")]
		public string Baslik { get; set; }

		[Display(Name = "Tarih")]
		public DateTime Tarih { get; set; } = DateTime.Now;

		[Display(Name = "Saat")]
		public TimeSpan Saat { get; set; } = DateTime.Now.TimeOfDay;

		[Display(Name = "Süre (Dakika)")]
		public int Sure { get; set; } = 60;

		[Display(Name = "Tür")]
		public string Turu { get; set; } = "Toplantı";

		[Display(Name = "Hatırlatıcı")]
		public bool HatirlaticiVarMi { get; set; } = true;

		[Display(Name = "Açıklama")]
		public string? Aciklama { get; set; }
	}

	// Sabit değerler
	public static class AjandaSabitleri
	{
		public static List<string> Turler => new()
		{
			"Etkinlik", "Toplantı", "Görev", "Randevu", "Hatırlatma",
			"Tatil", "Doğum Günü", "Proje", "Eğitim", "Diğer"
		};

		public static List<string> Durumlar => new()
		{
			"Planlandı", "Devam Ediyor", "Tamamlandı", "İptal Edildi", "Ertelendi"
		};

		public static List<string> Oncelikler => new()
		{
			"Düşük", "Normal", "Yüksek", "Acil"
		};

		public static List<string> HatirlaticiTurleri => new()
		{
			"Email", "SMS", "Sistem", "Popup"
		};

		public static List<string> TekrarTurleri => new()
		{
			"Günlük", "Haftalık", "Aylık", "Yıllık", "İş Günleri"
		};

		public static List<string> Renkler => new()
		{
			"#007bff", "#6c757d", "#28a745", "#dc3545", "#ffc107",
			"#fd7e14", "#6f42c1", "#e83e8c", "#20c997", "#17a2b8"
		};
	}
}