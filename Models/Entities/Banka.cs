using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.Entities
{
    public class Banka
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string BankaAdi { get; set; } = string.Empty;

        [StringLength(50)]
        public string? BankaKodu { get; set; }

        [StringLength(50)]
        public string? SwiftKodu { get; set; }

        [StringLength(20)]
        [Phone]
        public string? Telefon { get; set; }

        [StringLength(500)]
        public string? Adres { get; set; }

        public bool Aktif { get; set; } = true;

        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
    }
}
