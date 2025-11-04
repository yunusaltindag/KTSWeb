using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.Entities
{
    public class CekSenet
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string CekNo { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string Turu { get; set; } = "Çek"; // Çek, Senet

        [Required]
        [StringLength(20)]
        public string Tipi { get; set; } = "Müşteri"; // Müşteri (Alınan), Firma (Verilen)

        public int? CariId { get; set; }

        [StringLength(100)]
        public string? BankaSube { get; set; }

        [StringLength(50)]
        public string? HesapNo { get; set; }

        public decimal Tutar { get; set; }

        [StringLength(10)]
        public string ParaBirimi { get; set; } = "TRY";

        public DateTime VadeTarihi { get; set; }

        [StringLength(20)]
        public string Durum { get; set; } = "Portföyde"; // Portföyde, Ciro Edildi, Tahsil Edildi, Ödendi, Karşılıksız, İptal

        public DateTime? TahsilTarihi { get; set; }

        public DateTime? OdemeTarihi { get; set; }

        [StringLength(500)]
        public string? Aciklama { get; set; }

        public int OlusturanKullaniciId { get; set; }

        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

        public DateTime? GuncellemeTarihi { get; set; }

        // Navigation properties
        public Cari? Cari { get; set; }
    }
}
