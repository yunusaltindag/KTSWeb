using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.Entities
{
    public class Role
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string RolAdi { get; set; } = string.Empty;

        [StringLength(200)]
        public string? Aciklama { get; set; }

        [StringLength(20)]
        public string Renk { get; set; } = "#3B82F6";

        [StringLength(50)]
        public string Ikon { get; set; } = "bi-person";

        public bool Aktif { get; set; } = true;

        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

        // Permissions stored as JSON
        [StringLength(4000)]
        public string? Yetkiler { get; set; } = "{}";
    }
}
