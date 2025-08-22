using KTSWeb.Models.ViewModels;
using KTSWeb.Services;
using Microsoft.AspNetCore.Mvc;

namespace KTSWeb.Controllers
{
	public class RoleController : Controller
	{
		private readonly IRoleService _roleService;
		private readonly ILogger<RoleController> _logger;

		public RoleController(
			IRoleService roleService,
			ILogger<RoleController> logger)
		{
			_roleService = roleService;
			_logger = logger;
		}

		public async Task<IActionResult> Index()
		{
			var roles = await _roleService.GetAllRolesAsync();
			return View(roles);
		}

		public IActionResult Create()
		{
			var model = new RoleViewModel
			{
				Color = "#3B82F6",
				Icon = "bi-person",
				IsActive = true
			};

			ViewBag.Icons = GetBootstrapIcons();
			ViewBag.Colors = GetColorPalette();
			return View(model);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Create(RoleViewModel model)
		{
			if (ModelState.IsValid)
			{
				try
				{
					await _roleService.CreateRoleAsync(model);
					TempData["Success"] = "Rol başarıyla oluşturuldu.";
					return RedirectToAction(nameof(Index));
				}
				catch (InvalidOperationException ex)
				{
					TempData["Error"] = ex.Message;
				}
				catch (Exception ex)
				{
					_logger.LogError(ex, "Rol oluşturma hatası");
					TempData["Error"] = "Rol oluşturulurken bir hata oluştu.";
				}
			}

			ViewBag.Icons = GetBootstrapIcons();
			ViewBag.Colors = GetColorPalette();
			return View(model);
		}

		public async Task<IActionResult> Edit(int id)
		{
			var role = await _roleService.GetRoleByIdAsync(id);
			if (role == null)
				return NotFound();

			var permissions = await _roleService.GetRolePermissionsAsync(id);
			var roleService = _roleService as RoleService;

			var model = new RoleViewModel
			{
				Id = role.Id,
				RoleName = role.RoleName,
				Description = role.Description,
				Color = role.Color,
				Icon = role.Icon,
				IsActive = role.IsActive,
				Permissions = roleService?.MapToViewModel(permissions) ?? new ModulePermissionsViewModel()
			};

			ViewBag.Icons = GetBootstrapIcons();
			ViewBag.Colors = GetColorPalette();
			return View(model);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Edit(RoleViewModel model)
		{
			if (ModelState.IsValid)
			{
				try
				{
					var result = await _roleService.UpdateRoleAsync(model);
					if (result)
					{
						TempData["Success"] = "Rol başarıyla güncellendi.";
						return RedirectToAction(nameof(Index));
					}
					else
					{
						TempData["Error"] = "Rol bulunamadı.";
					}
				}
				catch (InvalidOperationException ex)
				{
					TempData["Error"] = ex.Message;
				}
				catch (Exception ex)
				{
					_logger.LogError(ex, "Rol güncelleme hatası");
					TempData["Error"] = "Rol güncellenirken bir hata oluştu.";
				}
			}

			ViewBag.Icons = GetBootstrapIcons();
			ViewBag.Colors = GetColorPalette();
			return View(model);
		}

		public async Task<IActionResult> Details(int id)
		{
			var role = await _roleService.GetRoleByIdAsync(id);
			if (role == null)
				return NotFound();

			var permissions = await _roleService.GetRolePermissionsAsync(id);
			ViewBag.Permissions = permissions;

			return View(role);
		}

		[HttpPost]
		public async Task<IActionResult> Delete(int id)
		{
			try
			{
				var canDelete = await _roleService.CanDeleteRoleAsync(id);
				if (!canDelete)
				{
					return Json(new { success = false, message = "Bu role sahip kullanıcılar bulunduğu için silinemez!" });
				}

				var result = await _roleService.DeleteRoleAsync(id);
				if (result)
				{
					return Json(new { success = true, message = "Rol başarıyla silindi!" });
				}
				else
				{
					return Json(new { success = false, message = "Rol bulunamadı!" });
				}
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Rol silme hatası");
				return Json(new { success = false, message = "Silme işlemi başarısız!" });
			}
		}

		public async Task<IActionResult> Permissions(int id)
		{
			var role = await _roleService.GetRoleByIdAsync(id);
			if (role == null)
				return NotFound();

			var permissions = await _roleService.GetRolePermissionsAsync(id);
			var roleService = _roleService as RoleService;

			var model = new RoleViewModel
			{
				Id = role.Id,
				RoleName = role.RoleName,
				Description = role.Description,
				Color = role.Color,
				Icon = role.Icon,
				IsActive = role.IsActive,
				Permissions = roleService?.MapToViewModel(permissions) ?? new ModulePermissionsViewModel()
			};

			return View(model);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Permissions(RoleViewModel model)
		{
			try
			{
				var roleService = _roleService as RoleService;
				if (roleService != null)
				{
					var permissions = roleService.MapToModulePermissions(model.Permissions);
					var result = await _roleService.SetRolePermissionsAsync(model.Id, permissions);

					if (result)
					{
						TempData["Success"] = "Rol yetkileri başarıyla güncellendi.";
						return RedirectToAction(nameof(Index));
					}
				}

				TempData["Error"] = "Yetkiler güncellenirken bir hata oluştu.";
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Rol yetkileri güncelleme hatası");
				TempData["Error"] = "Yetkiler güncellenirken bir hata oluştu.";
			}

			return View(model);
		}

		[HttpGet]
		public async Task<IActionResult> GetRolePermissions(int id)
		{
			try
			{
				var permissions = await _roleService.GetRolePermissionsAsync(id);
				return Json(new { success = true, permissions });
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Rol yetkileri alınırken hata");
				return Json(new { success = false, message = "Yetkiler alınamadı!" });
			}
		}

		[HttpPost]
		public async Task<IActionResult> SetModulePermission([FromBody] SetPermissionRequest request)
		{
			try
			{
				var permissions = await _roleService.GetRolePermissionsAsync(request.RoleId);

				// İlgili modülün yetkisini güncelle
				var permission = GetModulePermission(permissions, request.Module);
				SetPermissionValue(permission, request.Action, request.Value);

				var result = await _roleService.SetRolePermissionsAsync(request.RoleId, permissions);

				if (result)
				{
					return Json(new { success = true, message = "Yetki başarıyla güncellendi!" });
				}
				else
				{
					return Json(new { success = false, message = "Yetki güncellenemedi!" });
				}
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Modül yetkisi güncelleme hatası");
				return Json(new { success = false, message = "İşlem başarısız!" });
			}
		}

		// Yardımcı metodlar
		private List<string> GetBootstrapIcons()
		{
			return new List<string>
			{
				"bi-person", "bi-people", "bi-shield", "bi-key", "bi-gear",
				"bi-award", "bi-star", "bi-crown", "bi-gem", "bi-diamond",
				"bi-heart", "bi-lightning", "bi-fire", "bi-sun", "bi-moon"
			};
		}

		private List<object> GetColorPalette()
		{
			return new List<object>
			{
				new { kod = "#3B82F6", ad = "Mavi" },
				new { kod = "#EF4444", ad = "Kırmızı" },
				new { kod = "#10B981", ad = "Yeşil" },
				new { kod = "#F59E0B", ad = "Turuncu" },
				new { kod = "#8B5CF6", ad = "Mor" },
				new { kod = "#EC4899", ad = "Pembe" },
				new { kod = "#06B6D4", ad = "Cyan" },
				new { kod = "#84CC16", ad = "Lime" },
				new { kod = "#F97316", ad = "Portakal" },
				new { kod = "#6366F1", ad = "Indigo" },
				new { kod = "#14B8A6", ad = "Teal" },
				new { kod = "#64748B", ad = "Gri" }
			};
		}

		private Models.Entities.Permission GetModulePermission(Models.Entities.ModulePermissions permissions, string module)
		{
			return module.ToLower() switch
			{
				"stok" => permissions.Stok,
				"cari" => permissions.Cari,
				"satis" => permissions.Satis,
				"alis" => permissions.Alis,
				"kasa" => permissions.Kasa,
				"raporlar" => permissions.Raporlar,
				"ayarlar" => permissions.Ayarlar,
				"kullanicilar" => permissions.Kullanicilar,
				"doviz" => permissions.Doviz,
				_ => new Models.Entities.Permission()
			};
		}

		private void SetPermissionValue(Models.Entities.Permission permission, string action, bool value)
		{
			switch (action.ToLower())
			{
				case "view":
					permission.CanView = value;
					break;
				case "create":
					permission.CanCreate = value;
					break;
				case "edit":
					permission.CanEdit = value;
					break;
				case "delete":
					permission.CanDelete = value;
					break;
				case "export":
					permission.CanExport = value;
					break;
			}
		}
	}

	public class SetPermissionRequest
	{
		public int RoleId { get; set; }
		public string Module { get; set; }
		public string Action { get; set; }
		public bool Value { get; set; }
	}
}