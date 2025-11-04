using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.Entities
{
    public class Fatura
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string FaturaNo { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string FaturaTuru { get; set; } = "Satış"; // Satış, Alış, İade

        public DateTime FaturaTarihi { get; set; } = DateTime.Now;

        [Required]
        public int CariId { get; set; }

        public int? SubeId { get; set; }

        public int? StokFisiId { get; set; }

        [StringLength(10)]
        public string ParaBirimi { get; set; } = "TRY";

        public decimal? DovizKuru { get; set; }

        public decimal AraToplam { get; set; }

        public decimal ToplamKdv { get; set; }

        public decimal GenelToplam { get; set; }

        [StringLength(500)]
        public string? Aciklama { get; set; }

        public DateTime? VadeTarihi { get; set; }

        [StringLength(20)]
        public string Durum { get; set; } = "Açık"; // Açık, Kısmen Ödendi, Ödendi, İptal

        public decimal OdenenTutar { get; set; }

        public decimal KalanTutar { get; set; }

        public int OlusturanKullaniciId { get; set; }

        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

        public DateTime? GuncellemeTarihi { get; set; }

        // Navigation properties
        public Cari? Cari { get; set; }
        public Sube? Sube { get; set; }
        public StokFisi? StokFisi { get; set; }
        public ICollection<FaturaDetay>? Detaylar { get; set; }
    }
}
