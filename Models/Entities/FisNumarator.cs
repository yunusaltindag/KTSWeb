using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.Entities
{
    public class FisNumarator
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string FisTuru { get; set; } = string.Empty; // StokGiris, StokCikis, CariFisi, vb.

        [Required]
        [StringLength(20)]
        public string Prefix { get; set; } = string.Empty; // GRS, CKS, THS, vb.

        public int SonNumara { get; set; }

        public int BaslangicNumarasi { get; set; } = 1;

        public int NumaraUzunlugu { get; set; } = 6;

        public bool YilEkle { get; set; } = true;

        public bool AyEkle { get; set; } = false;

        [StringLength(100)]
        public string? Format { get; set; } // {PREFIX}-{YEAR}-{NUMBER} gibi

        public DateTime GuncellemeTarihi { get; set; } = DateTime.Now;
    }
}
