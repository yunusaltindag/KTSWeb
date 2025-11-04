using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.Entities
{
    public class BankaHesap
    {
        public int Id { get; set; }

        [Required]
        public int BankaId { get; set; }

        public int? SubeId { get; set; }

        [Required]
        [StringLength(100)]
        public string HesapAdi { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string HesapNo { get; set; } = string.Empty;

        [StringLength(50)]
        public string? IBAN { get; set; }

        [StringLength(10)]
        public string ParaBirimi { get; set; } = "TRY";

        public decimal Bakiye { get; set; }

        [StringLength(100)]
        public string? Yetkili { get; set; }

        [StringLength(500)]
        public string? Aciklama { get; set; }

        public bool Aktif { get; set; } = true;

        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

        // Navigation properties
        public Banka? Banka { get; set; }
        public Sube? Sube { get; set; }
    }
}
