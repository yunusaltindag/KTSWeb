using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.Entities
{
    public class StokMarka
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Marka adı zorunludur")]
        [StringLength(100)]
        public string MarkaAdi { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Aciklama { get; set; }

        [StringLength(200)]
        public string? LogoUrl { get; set; }

        public bool Aktif { get; set; } = true;

        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
    }
}
