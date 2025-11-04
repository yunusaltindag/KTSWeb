using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.Entities
{
    public class StokFisiDetay
    {
        public int Id { get; set; }

        public int StokFisiId { get; set; }

        public int StokId { get; set; }

        public int Miktar { get; set; }

        public decimal BirimFiyat { get; set; }

        public decimal KdvOrani { get; set; }

        public decimal Tutar { get; set; }

        public decimal KdvTutari { get; set; }

        public decimal ToplamTutar { get; set; }

        [StringLength(500)]
        public string? Aciklama { get; set; }

        // Sayım fişi için
        public int? SayilanMiktar { get; set; }
        public int? FarkMiktar { get; set; }

        public int SiraNo { get; set; }

        // Navigation properties
        public StokFisi? StokFisi { get; set; }
        public Stok? Stok { get; set; }
    }
}
