using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.Entities
{
    public class DepoTransferFisi
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string FisNo { get; set; } = string.Empty;

        public DateTime FisTarihi { get; set; } = DateTime.Now;

        [Required]
        public int KaynakDepoId { get; set; }

        [Required]
        public int HedefDepoId { get; set; }

        public int? KaynakSubeId { get; set; }

        public int? HedefSubeId { get; set; }

        [StringLength(500)]
        public string? Aciklama { get; set; }

        [StringLength(50)]
        public string? BelgeNo { get; set; }

        [StringLength(20)]
        public string Durum { get; set; } = "Taslak"; // Taslak, Yolda, Teslim Edildi, İptal

        public DateTime? SevkTarihi { get; set; }

        public DateTime? TeslimTarihi { get; set; }

        [StringLength(100)]
        public string? TeslimAlan { get; set; }

        [StringLength(100)]
        public string? TeslimEden { get; set; }

        public int OlusturanKullaniciId { get; set; }

        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

        public DateTime? GuncellemeTarihi { get; set; }

        // Navigation properties
        public Depo? KaynakDepo { get; set; }
        public Depo? HedefDepo { get; set; }
        public Sube? KaynakSube { get; set; }
        public Sube? HedefSube { get; set; }
        public ICollection<DepoTransferDetay>? Detaylar { get; set; }
    }
}
