using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.Entities
{
    public class Sube
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Şube kodu zorunludur")]
        [StringLength(50)]
        public string SubeKodu { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şube adı zorunludur")]
        [StringLength(100)]
        public string SubeAdi { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Adres { get; set; }

        [StringLength(100)]
        public string? Yetkili { get; set; }

        [StringLength(20)]
        [Phone]
        public string? Telefon { get; set; }

        [StringLength(100)]
        [EmailAddress]
        public string? Email { get; set; }

        [StringLength(20)]
        public string? VergiNo { get; set; }

        [StringLength(100)]
        public string? VergiDairesi { get; set; }

        public bool MerkezSubeMi { get; set; } = false;

        public bool Aktif { get; set; } = true;

        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
    }
}
