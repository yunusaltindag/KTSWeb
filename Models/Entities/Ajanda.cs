using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.Entities
{
	// Ajanda (Etkinlik/Görev)
	public class Ajanda
	{
		public int Id { get; set; }

		[Required]
		[StringLength(200)]
		public string Baslik { get; set; }

		public string? Aciklama { get; set; }

		[Required]
		public DateTime BaslangicTarihi { get; set; }

		public DateTime? BitisTarihi { get; set; }

		[StringLength(20)]
		public string Turu { get; set; } = "Görev"; // Görev, Randevu, Hatırlatma, Etkinlik

		[StringLength(20)]
		public string Durumu { get; set; } = "Beklemde"; // Beklemde, Devam Ediyor, Tamamlandı, İptal

		[StringLength(20)]
		public string Onceligi { get; set; } = "Normal"; // Düşük, Normal, Yüksek, Acil

		[StringLength(50)]
		public string Renk { get; set; } = "#3B82F6"; // Takvim rengi

		public bool TamGunMu { get; set; } = false;

		public bool HatirlaticiVarMi { get; set; } = false;

		public int? HatirlaticiDakika { get; set; } = 15; // Kaç dakika önce hatırlatılsın

		// Yeni eklenen eksik property'ler
		public int TamamlanmaYuzdesi { get; set; } = 0; // 0-100 arası

		[StringLength(20)]
		public string HatirlaticiTuru { get; set; } = "Email"; // Email, SMS, Bildirim

		public bool TekrarEdenMi { get; set; } = false;

		[StringLength(20)]
		public string? TekrarTuru { get; set; } // Günlük, Haftalık, Aylık, Yıllık

		public DateTime? TekrarBitis { get; set; } // Tekrar bitiş tarihi

		public int? CariId { get; set; }

		public int? SatisId { get; set; }

		[StringLength(100)]
		public string? Konum { get; set; }

		[StringLength(500)]
		public string? Notlar { get; set; }

		public int OlusturanKullaniciId { get; set; }

		public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

		public DateTime? GuncellemeTarihi { get; set; }

		// Navigation properties
		public virtual Cari? Cari { get; set; }
		public virtual ICollection<AjandaHatirlatici> Hatirlaticilar { get; set; } = new List<AjandaHatirlatici>();
	}
}