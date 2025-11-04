using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.Entities
{
    public class Depo
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Depo kodu zorunludur")]
        [StringLength(50)]
        public string DepoKodu { get; set; } = string.Empty;

        [Required(ErrorMessage = "Depo adı zorunludur")]
        [StringLength(100)]
        public string DepoAdi { get; set; } = string.Empty;

        public int? SubeId { get; set; }

        [StringLength(500)]
        public string? Adres { get; set; }

        [StringLength(100)]
        public string? Sorumlu { get; set; }

        [StringLength(20)]
        [Phone]
        public string? Telefon { get; set; }

        [StringLength(500)]
        public string? Aciklama { get; set; }

        public bool AnaDepoMu { get; set; } = false;

        public bool Aktif { get; set; } = true;

        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

        // Navigation
        public Sube? Sube { get; set; }
    }
}
