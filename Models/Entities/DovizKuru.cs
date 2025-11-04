using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.Entities
{
    public class DovizKuru
    {
        public int Id { get; set; }

        [Required]
        [StringLength(10)]
        public string DovizKodu { get; set; } = string.Empty; // USD, EUR, GBP

        [Required]
        [StringLength(50)]
        public string DovizAdi { get; set; } = string.Empty;

        [Range(0, double.MaxValue)]
        public decimal AlisFiyati { get; set; }

        [Range(0, double.MaxValue)]
        public decimal SatisFiyati { get; set; }

        public DateTime Tarih { get; set; }

        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

        [StringLength(50)]
        public string? Kaynak { get; set; } = "TCMB"; // TCMB, Manuel
    }
}
