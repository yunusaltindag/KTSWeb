using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.Entities
{
    public class ParaBirimi
    {
        public int Id { get; set; }

        [Required]
        [StringLength(10)]
        public string Kod { get; set; } = string.Empty; // TRY, USD, EUR, GBP

        [Required]
        [StringLength(50)]
        public string Ad { get; set; } = string.Empty;

        [StringLength(10)]
        public string Sembol { get; set; } = string.Empty; // ₺, $, €, £

        public bool Aktif { get; set; } = true;

        public bool VarsayilanMi { get; set; } = false;

        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
    }
}
