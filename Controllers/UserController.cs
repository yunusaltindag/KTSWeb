using KTSWeb.Models.ViewModels;
using KTSWeb.Services;
using Microsoft.AspNetCore.Mvc;

namespace KTSWeb.Controllers
{
	public class UserController : Controller
	{
		private readonly IUserService _userService;
		private readonly IRoleService _roleService;
		private readonly ILogger<UserController> _logger;

		public UserController(
			IUserService userService,
			IRoleService roleService,
			ILogger<UserController> logger)
		{
			_userService = userService;
			_roleService = roleService;
			_logger = logger;
		}

		public async Task<IActionResult> Index()
		{
			var users = await _userService.GetAllUsersAsync();
			return View(users);
		}

		public async Task<IActionResult> Create()
		{
			ViewBag.Roles = await _roleService.GetAllRolesAsync();
			return View(new UserViewModel());
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Create(UserViewModel model)
		{
			if (ModelState.IsValid)
			{
				try
				{
					// Şifre zorunluluğu kontrolü
					if (string.IsNullOrEmpty(model.Password))
					{
						ModelState.AddModelError("Password", "Şifre zorunludur");
					}
					else if (model.Password.Length < 6)
					{
						ModelState.AddModelError("Password", "Şifre en az 6 karakter olmalıdır");
					}

					if (ModelState.IsValid)
					{
						await _userService.CreateUserAsync(model);
						TempData["Success"] = "Kullanıcı başarıyla oluşturuldu.";
						return RedirectToAction(nameof(Index));
					}
				}
				catch (InvalidOperationException ex)
				{
					TempData["Error"] = ex.Message;
				}
				catch (Exception ex)
				{
					_logger.LogError(ex, "Kullanıcı oluşturma hatası");
					TempData["Error"] = "Kullanıcı oluşturulurken bir hata oluştu.";
				}
			}

			ViewBag.Roles = await _roleService.GetAllRolesAsync();
			return View(model);
		}

		public async Task<IActionResult> Edit(int id)
		{
			var user = await _userService.GetUserByIdAsync(id);
			if (user == null)
				return NotFound();

			var model = new UserViewModel
			{
				Id = user.Id,
				UserName = user.UserName,
				Email = user.Email,
				FirstName = user.FirstName,
				LastName = user.LastName,
				Phone = user.Phone,
				RoleId = user.RoleId,
				IsActive = user.IsActive,
				CurrentProfileImage = user.ProfileImage
			};

			ViewBag.Roles = await _roleService.GetAllRolesAsync();
			return View(model);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Edit(UserViewModel model)
		{
			if (ModelState.IsValid)
			{
				try
				{
					// Şifre değiştiriliyorsa kontrol et
					if (!string.IsNullOrEmpty(model.Password) && model.Password.Length < 6)
					{
						ModelState.AddModelError("Password", "Şifre en az 6 karakter olmalıdır");
					}

					if (ModelState.IsValid)
					{
						var result = await _userService.UpdateUserAsync(model);
						if (result)
						{
							TempData["Success"] = "Kullanıcı başarıyla güncellendi.";
							return RedirectToAction(nameof(Index));
						}
						else
						{
							TempData["Error"] = "Kullanıcı bulunamadı.";
						}
					}
				}
				catch (InvalidOperationException ex)
				{
					TempData["Error"] = ex.Message;
				}
				catch (Exception ex)
				{
					_logger.LogError(ex, "Kullanıcı güncelleme hatası");
					TempData["Error"] = "Kullanıcı güncellenirken bir hata oluştu.";
				}
			}

			ViewBag.Roles = await _roleService.GetAllRolesAsync();
			return View(model);
		}

		public async Task<IActionResult> Details(int id)
		{
			var user = await _userService.GetUserByIdAsync(id);
			if (user == null)
				return NotFound();

			return View(user);
		}

		[HttpPost]
		public async Task<IActionResult> Delete(int id)
		{
			try
			{
				var result = await _userService.DeleteUserAsync(id);
				if (result)
				{
					return Json(new { success = true, message = "Kullanıcı başarıyla silindi!" });
				}
				else
				{
					return Json(new { success = false, message = "Kullanıcı bulunamadı!" });
				}
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Kullanıcı silme hatası");
				return Json(new { success = false, message = "Silme işlemi başarısız!" });
			}
		}

		public async Task<IActionResult> ChangePassword()
		{
			return View();
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
		{
			if (ModelState.IsValid)
			{
				try
				{
					// Burada session'dan kullanıcı ID'si alınmalı
					// Şimdilik sabit bir değer kullanıyoruz
					var userId = 1; // HttpContext.Session.GetInt32("UserId") ?? 0;

					var result = await _userService.ChangePasswordAsync(userId, model.CurrentPassword, model.NewPassword);
					if (result)
					{
						TempData["Success"] = "Şifre başarıyla değiştirildi.";
						return RedirectToAction("Index", "Home");
					}
					else
					{
						TempData["Error"] = "Mevcut şifre yanlış.";
					}
				}
				catch (Exception ex)
				{
					_logger.LogError(ex, "Şifre değiştirme hatası");
					TempData["Error"] = "Şifre değiştirilirken bir hata oluştu.";
				}
			}

			return View(model);
		}

		[HttpPost]
		public async Task<IActionResult> ResetPassword(int id, string newPassword)
		{
			try
			{
				if (string.IsNullOrEmpty(newPassword) || newPassword.Length < 6)
				{
					return Json(new { success = false, message = "Şifre en az 6 karakter olmalıdır!" });
				}

				var result = await _userService.ResetPasswordAsync(id, newPassword);
				if (result)
				{
					return Json(new { success = true, message = "Şifre başarıyla sıfırlandı!" });
				}
				else
				{
					return Json(new { success = false, message = "Kullanıcı bulunamadı!" });
				}
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Şifre sıfırlama hatası");
				return Json(new { success = false, message = "Şifre sıfırlanırken hata oluştu!" });
			}
		}

		[HttpPost]
		public async Task<IActionResult> ToggleStatus(int id)
		{
			try
			{
				var user = await _userService.GetUserByIdAsync(id);
				if (user == null)
				{
					return Json(new { success = false, message = "Kullanıcı bulunamadı!" });
				}

				var model = new UserViewModel
				{
					Id = user.Id,
					UserName = user.UserName,
					Email = user.Email,
					FirstName = user.FirstName,
					LastName = user.LastName,
					Phone = user.Phone,
					RoleId = user.RoleId,
					IsActive = !user.IsActive,
					CurrentProfileImage = user.ProfileImage
				};

				var result = await _userService.UpdateUserAsync(model);
				if (result)
				{
					var statusText = model.IsActive ? "aktif" : "pasif";
					return Json(new { success = true, message = $"Kullanıcı durumu {statusText} olarak değiştirildi!" });
				}
				else
				{
					return Json(new { success = false, message = "Durum değiştirilemedi!" });
				}
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Kullanıcı durum değiştirme hatası");
				return Json(new { success = false, message = "İşlem başarısız!" });
			}
		}

		[HttpGet]
		public async Task<IActionResult> GetUserPermissions(int id)
		{
			try
			{
				var permissions = await _userService.GetUserPermissionsAsync(id);
				return Json(new { success = true, permissions });
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Kullanıcı yetkileri alınırken hata");
				return Json(new { success = false, message = "Yetkiler alınamadı!" });
			}
		}

		[HttpGet]
		public async Task<IActionResult> CheckUserName(string userName, int? id = null)
		{
			var user = await _userService.GetUserByUserNameAsync(userName);
			var isAvailable = user == null || (id.HasValue && user.Id == id.Value);
			return Json(isAvailable);
		}

		[HttpGet]
		public async Task<IActionResult> CheckEmail(string email, int? id = null)
		{
			var user = await _userService.GetUserByEmailAsync(email);
			var isAvailable = user == null || (id.HasValue && user.Id == id.Value);
			return Json(isAvailable);
		}
	}
}