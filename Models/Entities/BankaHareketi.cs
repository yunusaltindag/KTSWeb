using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.Entities
{
    public class BankaHareketi
    {
        public int Id { get; set; }

        public int BankaHesapId { get; set; }

        [Required]
        [StringLength(20)]
        public string HareketTipi { get; set; } = string.Empty; // Giriş, Çıkış, Havale, EFT, Virman

        public DateTime HareketTarihi { get; set; } = DateTime.Now;

        public decimal Tutar { get; set; }

        [StringLength(500)]
        public string? Aciklama { get; set; }

        [StringLength(50)]
        public string? BelgeNo { get; set; }

        [StringLength(50)]
        public string? ReferansNo { get; set; }

        public int? CariId { get; set; }

        public int? CariFisiId { get; set; }

        public int OlusturanKullaniciId { get; set; }

        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

        // Navigation properties
        public BankaHesap? BankaHesap { get; set; }
        public Cari? Cari { get; set; }
        public CariFisi? CariFisi { get; set; }
    }
}
