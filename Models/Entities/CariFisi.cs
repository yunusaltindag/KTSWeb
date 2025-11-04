using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.Entities
{
    public class CariFisi
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string FisNo { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string FisTuru { get; set; } = string.Empty; // Tahsilat, Ödeme

        public DateTime FisTarihi { get; set; } = DateTime.Now;

        [Required]
        public int CariId { get; set; }

        public int? SubeId { get; set; }

        [StringLength(20)]
        public string OdemeTipi { get; set; } = "Nakit"; // Nakit, Kredi Kartı, Çek, Havale

        [StringLength(10)]
        public string ParaBirimi { get; set; } = "TRY";

        public decimal? DovizKuru { get; set; }

        public decimal Tutar { get; set; }

        public decimal TutarTL { get; set; } // TL karşılığı

        [StringLength(500)]
        public string? Aciklama { get; set; }

        [StringLength(50)]
        public string? BelgeNo { get; set; }

        // Kredi Kartı için
        [StringLength(50)]
        public string? KartSonDort { get; set; }

        [StringLength(100)]
        public string? KartBankasi { get; set; }

        public int? TaksitSayisi { get; set; }

        // Çek için
        public int? CekId { get; set; }

        // Banka için
        public int? BankaHesapId { get; set; }

        [StringLength(20)]
        public string Durum { get; set; } = "Onaylandı"; // Taslak, Onaylandı, İptal

        public int OlusturanKullaniciId { get; set; }

        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

        public DateTime? GuncellemeTarihi { get; set; }

        // Navigation properties
        public Cari? Cari { get; set; }
        public Sube? Sube { get; set; }
        public CekSenet? Cek { get; set; }
        public BankaHesap? BankaHesap { get; set; }
    }
}
