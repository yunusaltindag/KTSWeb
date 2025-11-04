using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.Entities
{
    public class User
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string KullaniciAdi { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [StringLength(500)]
        public string PasswordHash { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string Ad { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string Soyad { get; set; } = string.Empty;

        [StringLength(20)]
        [Phone]
        public string? Telefon { get; set; }

        public int RoleId { get; set; }

        public int? SubeId { get; set; }

        [StringLength(200)]
        public string? ProfilResmi { get; set; }

        public bool Aktif { get; set; } = true;

        public DateTime? SonGirisTarihi { get; set; }

        [StringLength(50)]
        public string? SonGirisIP { get; set; }

        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

        public DateTime? GuncellemeTarihi { get; set; }

        // Navigation properties
        public Role? Role { get; set; }
        public Sube? Sube { get; set; }
    }
}
