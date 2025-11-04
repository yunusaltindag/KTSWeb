using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.Entities
{
    public class Cari
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Cari kodu zorunludur")]
        [StringLength(50)]
        public string CariKodu { get; set; } = string.Empty;

        [Required(ErrorMessage = "Cari adı zorunludur")]
        [StringLength(200)]
        public string CariAdi { get; set; } = string.Empty;

        [Required(ErrorMessage = "Cari tipi zorunludur")]
        [StringLength(20)]
        public string CariTipi { get; set; } = "Müşteri"; // Müşteri, Tedarikçi, Her İkisi

        [StringLength(20)]
        public string? VergiNo { get; set; }

        [StringLength(20)]
        [Phone]
        public string? Telefon { get; set; }

        [StringLength(100)]
        [EmailAddress]
        public string? Email { get; set; }

        [StringLength(500)]
        public string? Adres { get; set; }

        public decimal Bakiye { get; set; }

        public decimal KrediLimiti { get; set; }

        public bool Aktif { get; set; } = true;

        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

        public DateTime? GuncellemeTarihi { get; set; }
    }
}
