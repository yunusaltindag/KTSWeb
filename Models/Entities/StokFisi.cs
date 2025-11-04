using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.Entities
{
    public class StokFisi
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string FisNo { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string FisTuru { get; set; } = string.Empty; // Giriş, Çıkış, Sayım, Fire, İade

        public DateTime FisTarihi { get; set; } = DateTime.Now;

        public int DepoId { get; set; }

        public int? SubeId { get; set; }

        public int? CariId { get; set; }

        [StringLength(10)]
        public string ParaBirimi { get; set; } = "TRY";

        public decimal? DovizKuru { get; set; }

        public decimal ToplamTutar { get; set; }

        public decimal ToplamKdv { get; set; }

        public decimal GenelToplam { get; set; }

        [StringLength(500)]
        public string? Aciklama { get; set; }

        [StringLength(50)]
        public string? BelgeNo { get; set; }

        [StringLength(50)]
        public string? ReferansNo { get; set; }

        [StringLength(20)]
        public string Durum { get; set; } = "Taslak"; // Taslak, Onaylandı, İptal

        public DateTime? OnayTarihi { get; set; }

        public int? OnaylayanKullaniciId { get; set; }

        public int OlusturanKullaniciId { get; set; }

        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

        public DateTime? GuncellemeTarihi { get; set; }

        // Navigation properties
        public Depo? Depo { get; set; }
        public Sube? Sube { get; set; }
        public Cari? Cari { get; set; }
        public ICollection<StokFisiDetay>? Detaylar { get; set; }
    }
}
