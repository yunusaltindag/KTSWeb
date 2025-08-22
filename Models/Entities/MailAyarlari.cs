using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.Entities
{
	// Mail Ayarları
	public class MailAyarlari
	{
		public int Id { get; set; }

		[Required]
		[StringLength(100)]
		public string ProfilAdi { get; set; }

		[Required]
		[StringLength(100)]
		public string SmtpSunucu { get; set; } = "smtp.gmail.com";

		public int SmtpPort { get; set; } = 587;

		[Required]
		[EmailAddress]
		public string EmailAdresi { get; set; }

		[Required]
		public string Sifre { get; set; } // Şifrelenmiş olarak saklanacak

		[StringLength(100)]
		public string GonderenAdi { get; set; }

		public bool SslKullan { get; set; } = true;

		public bool VarsayilanMi { get; set; } = false;

		public bool Aktif { get; set; } = true;

		public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

		public DateTime? GuncellemeTarihi { get; set; }
	}

	// SMS Ayarları
	public class SmsAyarlari
	{
		public int Id { get; set; }

		[Required]
		[StringLength(50)]
		public string SaglaciAdi { get; set; } // NetGSM, İletimerkezi, Twilio vb.

		[StringLength(100)]
		public string ApiUrl { get; set; }

		[Required]
		[StringLength(100)]
		public string KullaniciAdi { get; set; }

		[Required]
		public string Sifre { get; set; } // Şifrelenmiş

		[StringLength(50)]
		public string ApiAnahtari { get; set; }

		[StringLength(20)]
		public string Baslik { get; set; } // SMS başlığı

		public bool VarsayilanMi { get; set; } = false;

		public bool Aktif { get; set; } = true;

		public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

		public DateTime? GuncellemeTarihi { get; set; }
	}

	// Mail Geçmişi
	public class MailGecmisi
	{
		public int Id { get; set; }

		[Required]
		[EmailAddress]
		public string AliciEmail { get; set; }

		[StringLength(200)]
		public string AliciAdi { get; set; }

		[Required]
		[StringLength(300)]
		public string Konu { get; set; }

		[Required]
		public string Icerik { get; set; } // HTML içerik

		public string? EkDosyalar { get; set; } // JSON array

		[StringLength(20)]
		public string Durum { get; set; } = "Beklemede"; // Beklemede, Gönderildi, Hata

		public string? HataMesaji { get; set; }

		public DateTime? GonderimTarihi { get; set; }

		public int? CariId { get; set; }

		public int? KampanyaId { get; set; }

		[StringLength(20)]
		public string MailTuru { get; set; } = "Genel"; // Genel, Fatura, Hatırlatma, Kampanya

		public int GonderenKullaniciId { get; set; }

		public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

		// Navigation properties
		public virtual Cari? Cari { get; set; }
	}

	// SMS Geçmişi
	public class SmsGecmisi
	{
		public int Id { get; set; }

		[Required]
		[Phone]
		public string TelefonNo { get; set; }

		[StringLength(200)]
		public string AliciAdi { get; set; }

		[Required]
		[StringLength(500)]
		public string Mesaj { get; set; }

		[StringLength(20)]
		public string Durum { get; set; } = "Beklemede"; // Beklemede, Gönderildi, Hata

		public string? HataMesaji { get; set; }

		public DateTime? GonderimTarihi { get; set; }

		public int? CariId { get; set; }

		public int? KampanyaId { get; set; }

		[StringLength(20)]
		public string SmsTuru { get; set; } = "Genel"; // Genel, Hatırlatma, Kampanya

		public int GonderenKullaniciId { get; set; }

		public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

		// Navigation properties
		public virtual Cari? Cari { get; set; }
	}

	// Ajanda (Etkinlik/Görev)
	

	// Ajanda Hatırlatıcıları
	public class AjandaHatirlatici
	{
		public int Id { get; set; }

		public int AjandaId { get; set; }

		public DateTime HatirlatmaTarihi { get; set; }

		[StringLength(20)]
		public string HatirlatmaTuru { get; set; } = "Email"; // Email, SMS, Bildirim

		[StringLength(300)]
		public string Mesaj { get; set; }

		public bool GonderildiMi { get; set; } = false;

		public DateTime? GonderimTarihi { get; set; }

		public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

		// Navigation properties
		public virtual Ajanda Ajanda { get; set; }
	}

	// Mail/SMS Kampanyaları
	public class Kampanya
	{
		public int Id { get; set; }

		[Required]
		[StringLength(200)]
		public string KampanyaAdi { get; set; }

		[StringLength(20)]
		public string Turu { get; set; } = "Email"; // Email, SMS, Karma

		[StringLength(20)]
		public string Durumu { get; set; } = "Taslak"; // Taslak, Hazır, Gönderiliyor, Tamamlandı

		[StringLength(300)]
		public string? Konu { get; set; } // Mail için

		[Required]
		public string Icerik { get; set; }

		public DateTime? GonderimTarihi { get; set; }

		public DateTime? BaslangicTarihi { get; set; }

		public int? HedefCariSayisi { get; set; }

		public int? GonderilenSayisi { get; set; } = 0;

		public int? BasariliSayisi { get; set; } = 0;

		public int? HataliSayisi { get; set; } = 0;

		[StringLength(1000)]
		public string? HedefFiltresi { get; set; } // JSON filtre kriterleri

		public int OlusturanKullaniciId { get; set; }

		public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

		public DateTime? GuncellemeTarihi { get; set; }

		// Navigation properties
		public virtual ICollection<MailGecmisi> MailGecmisleri { get; set; } = new List<MailGecmisi>();
		public virtual ICollection<SmsGecmisi> SmsGecmisleri { get; set; } = new List<SmsGecmisi>();
	}

	// Mail Şablonları
	public class MailSablonu
	{
		public int Id { get; set; }

		[Required]
		[StringLength(100)]
		public string SablonAdi { get; set; }

		[StringLength(300)]
		public string Konu { get; set; }

		[Required]
		public string HtmlIcerik { get; set; }

		public string? TextIcerik { get; set; }

		[StringLength(20)]
		public string Kategori { get; set; } = "Genel"; // Genel, Fatura, Hatırlatma vb.

		[StringLength(1000)]
		public string? Degiskenler { get; set; } // JSON - {firmaAdi}, {cariAdi} vb.

		public bool VarsayilanMi { get; set; } = false;

		public bool Aktif { get; set; } = true;

		public int OlusturanKullaniciId { get; set; }

		public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

		public DateTime? GuncellemeTarihi { get; set; }
	}

	// SMS Şablonları
	public class SmsSablonu
	{
		public int Id { get; set; }

		[Required]
		[StringLength(100)]
		public string SablonAdi { get; set; }

		[Required]
		[StringLength(500)]
		public string Icerik { get; set; }

		[StringLength(20)]
		public string Kategori { get; set; } = "Genel";

		[StringLength(500)]
		public string? Degiskenler { get; set; } // JSON

		public bool VarsayilanMi { get; set; } = false;

		public bool Aktif { get; set; } = true;

		public int OlusturanKullaniciId { get; set; }

		public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

		public DateTime? GuncellemeTarihi { get; set; }
	}

	// İletişim Logları (Genel takip için)
	public class IletisimLogu
	{
		public int Id { get; set; }

		[StringLength(20)]
		public string IletisimTuru { get; set; } // Email, SMS

		[StringLength(100)]
		public string Alici { get; set; }

		[StringLength(300)]
		public string Konu { get; set; }

		[StringLength(20)]
		public string Durum { get; set; }

		public string? HataMesaji { get; set; }

		public DateTime? GonderimTarihi { get; set; }

		public int? CariId { get; set; }

		public int? KampanyaId { get; set; }

		public int GonderenKullaniciId { get; set; }

		public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
	}
}