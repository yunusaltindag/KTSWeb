using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.Entities
{
    public class Stok
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Stok kodu zorunludur")]
        [StringLength(50)]
        public string StokKodu { get; set; } = string.Empty;

        [Required(ErrorMessage = "Stok adı zorunludur")]
        [StringLength(200)]
        public string StokAdi { get; set; } = string.Empty;

        [StringLength(50)]
        public string? Barkod { get; set; }

        [StringLength(20)]
        public string Birimi { get; set; } = "Adet";

        [Range(0, double.MaxValue, ErrorMessage = "Alış fiyatı 0'dan büyük olmalıdır")]
        public decimal AlisFiyati { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Satış fiyatı 0'dan büyük olmalıdır")]
        public decimal SatisFiyati { get; set; }

        [Range(0, 100)]
        public decimal KdvOrani { get; set; } = 20;

        public int MevcutMiktar { get; set; }

        public int MinimumStok { get; set; }

        public int MaksimumStok { get; set; }

        [StringLength(500)]
        public string? Aciklama { get; set; }

        public int? KategoriId { get; set; }

        public int? MarkaId { get; set; }

        [StringLength(50)]
        public string? RafKodu { get; set; }

        public bool Aktif { get; set; } = true;

        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

        public DateTime? GuncellemeTarihi { get; set; }

        // Navigation properties
        public StokKategori? Kategori { get; set; }
        public StokMarka? Marka { get; set; }
    }
}
