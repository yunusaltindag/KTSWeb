using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.ViewModels
{
	public class UserViewModel
	{
		public int Id { get; set; }

		[Display(Name = "Kullanıcı Adı")]
		[Required(ErrorMessage = "Kullanıcı adı zorunludur")]
		[StringLength(50, ErrorMessage = "Kullanıcı adı en fazla 50 karakter olabilir")]
		public string UserName { get; set; }

		[Display(Name = "E-posta")]
		[Required(ErrorMessage = "E-posta zorunludur")]
		[EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz")]
		public string Email { get; set; }

		[Display(Name = "Şifre")]
		[DataType(DataType.Password)]
		public string Password { get; set; }

		[Display(Name = "Şifre Tekrar")]
		[DataType(DataType.Password)]
		[Compare("Password", ErrorMessage = "Şifreler eşleşmiyor")]
		public string ConfirmPassword { get; set; }

		[Display(Name = "Ad")]
		[Required(ErrorMessage = "Ad zorunludur")]
		public string FirstName { get; set; }

		[Display(Name = "Soyad")]
		[Required(ErrorMessage = "Soyad zorunludur")]
		public string LastName { get; set; }

		[Display(Name = "Telefon")]
		[Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz")]
		public string Phone { get; set; }

		[Display(Name = "Profil Resmi")]
		public IFormFile ProfileImageFile { get; set; }

		public string CurrentProfileImage { get; set; }

		[Display(Name = "Rol")]
		[Required(ErrorMessage = "Rol seçilmelidir")]
		public int RoleId { get; set; }

		[Display(Name = "Aktif")]
		public bool IsActive { get; set; } = true;

		// Computed Properties
		public string FullName => $"{FirstName} {LastName}";
		public bool IsEdit => Id > 0;
	}

	public class RoleViewModel
	{
		public int Id { get; set; }

		[Display(Name = "Rol Adı")]
		[Required(ErrorMessage = "Rol adı zorunludur")]
		public string RoleName { get; set; }

		[Display(Name = "Açıklama")]
		public string Description { get; set; }

		[Display(Name = "Renk")]
		public string Color { get; set; } = "#3B82F6";

		[Display(Name = "İkon")]
		public string Icon { get; set; } = "bi-person";

		[Display(Name = "Aktif")]
		public bool IsActive { get; set; } = true;

		// Yetki Ayarları
		public ModulePermissionsViewModel Permissions { get; set; } = new();
	}

	public class ModulePermissionsViewModel
	{
		public PermissionViewModel Stok { get; set; } = new();
		public PermissionViewModel Cari { get; set; } = new();
		public PermissionViewModel Satis { get; set; } = new();
		public PermissionViewModel Alis { get; set; } = new();
		public PermissionViewModel Kasa { get; set; } = new();
		public PermissionViewModel Raporlar { get; set; } = new();
		public PermissionViewModel Ayarlar { get; set; } = new();
		public PermissionViewModel Kullanicilar { get; set; } = new();
		public PermissionViewModel Doviz { get; set; } = new();
	}

	public class PermissionViewModel
	{
		[Display(Name = "Görüntüle")]
		public bool CanView { get; set; }

		[Display(Name = "Oluştur")]
		public bool CanCreate { get; set; }

		[Display(Name = "Düzenle")]
		public bool CanEdit { get; set; }

		[Display(Name = "Sil")]
		public bool CanDelete { get; set; }

		[Display(Name = "Dışa Aktar")]
		public bool CanExport { get; set; }
	}

	public class LoginViewModel
	{
		[Display(Name = "Kullanıcı Adı veya E-posta")]
		[Required(ErrorMessage = "Kullanıcı adı veya e-posta zorunludur")]
		public string UserNameOrEmail { get; set; }

		[Display(Name = "Şifre")]
		[Required(ErrorMessage = "Şifre zorunludur")]
		[DataType(DataType.Password)]
		public string Password { get; set; }

		[Display(Name = "Beni Hatırla")]
		public bool RememberMe { get; set; }

		public string ReturnUrl { get; set; } = string.Empty;
	}

	public class ChangePasswordViewModel
	{
		[Display(Name = "Mevcut Şifre")]
		[Required(ErrorMessage = "Mevcut şifre zorunludur")]
		[DataType(DataType.Password)]
		public string CurrentPassword { get; set; }

		[Display(Name = "Yeni Şifre")]
		[Required(ErrorMessage = "Yeni şifre zorunludur")]
		[StringLength(100, MinimumLength = 6, ErrorMessage = "Şifre en az 6 karakter olmalıdır")]
		[DataType(DataType.Password)]
		public string NewPassword { get; set; }

		[Display(Name = "Yeni Şifre Tekrar")]
		[DataType(DataType.Password)]
		[Compare("NewPassword", ErrorMessage = "Şifreler eşleşmiyor")]
		public string ConfirmPassword { get; set; }
	}
}