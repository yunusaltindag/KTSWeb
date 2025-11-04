using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.Entities
{
    public class DepoTransferDetay
    {
        public int Id { get; set; }

        public int DepoTransferFisiId { get; set; }

        public int StokId { get; set; }

        public int Miktar { get; set; }

        public int? TeslimAlinanMiktar { get; set; }

        [StringLength(500)]
        public string? Aciklama { get; set; }

        public int SiraNo { get; set; }

        // Navigation properties
        public DepoTransferFisi? DepoTransferFisi { get; set; }
        public Stok? Stok { get; set; }
    }
}
