using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.Entities
{
    public class StokHareketi
    {
        public int Id { get; set; }

        public int StokId { get; set; }

        public int? CariId { get; set; }

        [Required]
        [StringLength(20)]
        public string HareketTipi { get; set; } = string.Empty; // Giriş, Çıkış, İade, Sayım

        [Required]
        public int Miktar { get; set; }

        public decimal BirimFiyat { get; set; }

        public decimal ToplamTutar { get; set; }

        [Required]
        public DateTime HareketTarihi { get; set; } = DateTime.Now;

        [StringLength(500)]
        public string? Aciklama { get; set; }

        [StringLength(50)]
        public string? BelgeNo { get; set; }

        public int? KullaniciId { get; set; }

        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

        // Navigation properties
        public Stok? Stok { get; set; }
        public Cari? Cari { get; set; }
    }
}
