using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Models.Entities
{
	public class Role
	{
		public int Id { get; set; }

		[Required(ErrorMessage = "Rol adı zorunludur")]
		[StringLength(50, ErrorMessage = "Rol adı en fazla 50 karakter olabilir")]
		public string RoleName { get; set; }

		public string Description { get; set; }

		public string Color { get; set; } = "#3B82F6";

		public string Icon { get; set; } = "bi-person";

		public bool IsActive { get; set; } = true;

		public DateTime CreatedDate { get; set; } = DateTime.Now;

		// Yetkiler (JSON formatında saklanacak)
		public string Permissions { get; set; } = "{}";

		// Navigation Properties
		public virtual ICollection<User> Users { get; set; }
	}

	// Yetki modeli
	public class Permission
	{
		public bool CanView { get; set; }
		public bool CanCreate { get; set; }
		public bool CanEdit { get; set; }
		public bool CanDelete { get; set; }
		public bool CanExport { get; set; }
	}

	// Modül yetkileri
	public class ModulePermissions
	{
		public Permission Stok { get; set; } = new();
		public Permission Cari { get; set; } = new();
		public Permission Satis { get; set; } = new();
		public Permission Alis { get; set; } = new();
		public Permission Kasa { get; set; } = new();
		public Permission Raporlar { get; set; } = new();
		public Permission Ayarlar { get; set; } = new();
		public Permission Kullanicilar { get; set; } = new();
		public Permission Doviz { get; set; } = new();
	}
}
