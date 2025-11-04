using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.Entities
{
    public class StokKategori
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Kategori adı zorunludur")]
        [StringLength(100)]
        public string KategoriAdi { get; set; } = string.Empty;

        [StringLength(50)]
        public string? KategoriKodu { get; set; }

        [StringLength(500)]
        public string? Aciklama { get; set; }

        public int? UstKategoriId { get; set; }

        [StringLength(20)]
        public string Renk { get; set; } = "#3B82F6";

        [StringLength(50)]
        public string Ikon { get; set; } = "bi-box";

        public bool Aktif { get; set; } = true;

        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

        // Navigation
        public StokKategori? UstKategori { get; set; }
    }
}
