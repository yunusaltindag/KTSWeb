using System.ComponentModel.DataAnnotations;
using System.Data;

namespace KTSWeb.Models.Entities
{
	public class User
	{
		public int Id { get; set; }

		[Required(ErrorMessage = "Kullanıcı adı zorunludur")]
		[StringLength(50, ErrorMessage = "Kullanıcı adı en fazla 50 karakter olabilir")]
		public string UserName { get; set; }

		[Required(ErrorMessage = "E-posta zorunludur")]
		[EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz")]
		public string Email { get; set; }

		[Required(ErrorMessage = "Şifre zorunludur")]
		public string PasswordHash { get; set; }

		[Required(ErrorMessage = "Ad zorunludur")]
		[StringLength(50, ErrorMessage = "Ad en fazla 50 karakter olabilir")]
		public string FirstName { get; set; }

		[Required(ErrorMessage = "Soyad zorunludur")]
		[StringLength(50, ErrorMessage = "Soyad en fazla 50 karakter olabilir")]
		public string LastName { get; set; }

		public string Phone { get; set; }

		public string ProfileImage { get; set; }

		public int RoleId { get; set; }

		public bool IsActive { get; set; } = true;

		public bool IsEmailConfirmed { get; set; } = false;

		public DateTime? LastLoginDate { get; set; }

		public string LastLoginIP { get; set; }

		public DateTime CreatedDate { get; set; } = DateTime.Now;

		public DateTime? UpdatedDate { get; set; }

		public int? CreatedBy { get; set; }

		public int? UpdatedBy { get; set; }

		// Navigation Properties
		public virtual Role Role { get; set; }

		// Computed Properties
		public string FullName => $"{FirstName} {LastName}";

		public string StatusText => IsActive ? "Aktif" : "Pasif";
	}
}
