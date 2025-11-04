using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.Entities
{
    public class FaturaDetay
    {
        public int Id { get; set; }

        public int FaturaId { get; set; }

        public int? StokId { get; set; }

        [StringLength(200)]
        public string? Aciklama { get; set; }

        public int Miktar { get; set; }

        public decimal BirimFiyat { get; set; }

        public decimal KdvOrani { get; set; }

        public decimal Tutar { get; set; }

        public decimal KdvTutari { get; set; }

        public decimal ToplamTutar { get; set; }

        public int SiraNo { get; set; }

        // Navigation properties
        public Fatura? Fatura { get; set; }
        public Stok? Stok { get; set; }
    }
}
