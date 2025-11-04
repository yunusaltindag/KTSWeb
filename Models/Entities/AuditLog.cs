using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.Entities
{
    public class AuditLog
    {
        public int Id { get; set; }

        public int KullaniciId { get; set; }

        [Required]
        [StringLength(50)]
        public string Islem { get; set; } = string.Empty; // Create, Update, Delete, View

        [Required]
        [StringLength(100)]
        public string TabloAdi { get; set; } = string.Empty;

        public int? KayitId { get; set; }

        [StringLength(2000)]
        public string? EskiDeger { get; set; }

        [StringLength(2000)]
        public string? YeniDeger { get; set; }

        [StringLength(50)]
        public string? IPAdresi { get; set; }

        [StringLength(500)]
        public string? UserAgent { get; set; }

        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

        // Navigation
        public User? Kullanici { get; set; }
    }
}
