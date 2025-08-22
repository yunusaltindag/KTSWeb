using KTSWeb.Models.ViewModels;
using KTSWeb.Services;
using KTSWeb.Helpers;
using Microsoft.AspNetCore.Mvc;

namespace KTSWeb.Controllers
{
	public class AuthController : Controller
	{
		private readonly IUserService _userService;
		private readonly ILogger<AuthController> _logger;

		public AuthController(
			IUserService userService,
			ILogger<AuthController> logger)
		{
			_userService = userService;
			_logger = logger;
		}

		[HttpGet]
		public IActionResult Login(string returnUrl = null)
		{
			// Zaten giriş yapmışsa yönlendir
			if (IsUserLoggedIn())
			{
				return RedirectToLocal(returnUrl);
			}

			ViewData["ReturnUrl"] = returnUrl;
			return View();
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Login(LoginViewModel model, string returnUrl = null)
		{
			ViewData["ReturnUrl"] = returnUrl;

			
				try
				{
					var user = await _userService.AuthenticateAsync(model.UserNameOrEmail, model.Password);

					if (user != null)
					{
						// Session'a kullanıcı bilgilerini kaydet
						HttpContext.Session.SetUserSession(user);

						// Son giriş bilgilerini güncelle
						var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
						await _userService.UpdateLastLoginAsync(user.Id, ipAddress);

						_logger.LogInformation($"Kullanıcı giriş yaptı: {user.UserName}");

						TempData["Success"] = $"Hoş geldiniz, {user.FullName}!";

						return RedirectToLocal(returnUrl);
					}
					else
					{
						ModelState.AddModelError(string.Empty, "Kullanıcı adı/e-posta veya şifre hatalı.");
						_logger.LogWarning($"Başarısız giriş denemesi: {model.UserNameOrEmail}");
					}
				}
				catch (Exception ex)
				{
					_logger.LogError(ex, "Giriş yapılırken hata oluştu");
					ModelState.AddModelError(string.Empty, "Giriş yapılırken bir hata oluştu.");
				}
			

			return View(model);
		}

		[HttpPost]
		public IActionResult Logout()
		{
			var userName = HttpContext.Session.GetUserName();

			// Session'ı temizle
			HttpContext.Session.ClearUserSession();

			_logger.LogInformation($"Kullanıcı çıkış yaptı: {userName}");
			TempData["Success"] = "Başarıyla çıkış yaptınız.";

			return RedirectToAction("Login");
		}

		[HttpGet]
		public async Task<IActionResult> Profile()
		{
			var userId = HttpContext.Session.GetUserId();
			if (!userId.HasValue)
				return RedirectToAction("Login");

			var user = await _userService.GetUserByIdAsync(userId.Value);
			if (user == null)
				return RedirectToAction("Login");

			var model = new UserViewModel
			{
				Id = user.Id,
				UserName = user.UserName,
				Email = user.Email,
				FirstName = user.FirstName,
				LastName = user.LastName,
				Phone = user.Phone,
				CurrentProfileImage = user.ProfileImage
			};

			return View(model);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Profile(UserViewModel model)
		{
			var userId = HttpContext.Session.GetUserId();
			if (!userId.HasValue || userId.Value != model.Id)
				return RedirectToAction("Login");

			// Şifre alanlarını model validation'dan çıkar
			ModelState.Remove("Password");
			ModelState.Remove("ConfirmPassword");
			ModelState.Remove("RoleId");

			if (ModelState.IsValid)
			{
				try
				{
					// Mevcut kullanıcı bilgilerini al
					var existingUser = await _userService.GetUserByIdAsync(model.Id);
					if (existingUser == null)
						return RedirectToAction("Login");

					// Rol bilgisini koru
					model.RoleId = existingUser.RoleId;
					model.IsActive = existingUser.IsActive;

					var result = await _userService.UpdateUserAsync(model);
					if (result)
					{
						// Session bilgilerini güncelle
						HttpContext.Session.UpdateUserSession(model.FullName, model.Email, model.CurrentProfileImage);

						TempData["Success"] = "Profil bilgileri başarıyla güncellendi.";
						return RedirectToAction("Profile");
					}
					else
					{
						TempData["Error"] = "Profil güncellenirken bir hata oluştu.";
					}
				}
				catch (InvalidOperationException ex)
				{
					TempData["Error"] = ex.Message;
				}
				catch (Exception ex)
				{
					_logger.LogError(ex, "Profil güncelleme hatası");
					TempData["Error"] = "Profil güncellenirken bir hata oluştu.";
				}
			}

			return View(model);
		}

		[HttpGet]
		public IActionResult ChangePassword()
		{
			if (!IsUserLoggedIn())
				return RedirectToAction("Login");

			return View();
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
		{
			if (!IsUserLoggedIn())
				return RedirectToAction("Login");

			if (ModelState.IsValid)
			{
				try
				{
					var userId = HttpContext.Session.GetUserId().Value;
					var result = await _userService.ChangePasswordAsync(userId, model.CurrentPassword, model.NewPassword);

					if (result)
					{
						TempData["Success"] = "Şifre başarıyla değiştirildi.";
						return RedirectToAction("Profile");
					}
					else
					{
						ModelState.AddModelError("CurrentPassword", "Mevcut şifre yanlış.");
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

		[HttpGet]
		public async Task<IActionResult> CheckAccess(string module, string action)
		{
			var userId = HttpContext.Session.GetUserId();
			if (!userId.HasValue)
				return Json(new { hasAccess = false });

			try
			{
				var hasPermission = await _userService.HasPermissionAsync(userId.Value, module, action);
				return Json(new { hasAccess = hasPermission });
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Yetki kontrolü hatası");
				return Json(new { hasAccess = false });
			}
		}

		[HttpGet]
		public async Task<IActionResult> GetCurrentUserPermissions()
		{
			var userId = HttpContext.Session.GetUserId();
			if (!userId.HasValue)
				return Json(new { success = false });

			try
			{
				var permissions = await _userService.GetUserPermissionsAsync(userId.Value);
				return Json(new { success = true, permissions });
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Kullanıcı yetkileri alınırken hata");
				return Json(new { success = false });
			}
		}

		// Yardımcı metodlar
		private bool IsUserLoggedIn()
		{
			return HttpContext.Session.IsUserLoggedIn();
		}

		private IActionResult RedirectToLocal(string returnUrl)
		{
			// returnUrl null veya boş ise ana sayfaya yönlendir
			if (string.IsNullOrEmpty(returnUrl))
			{
				return RedirectToAction("Index", "Home");
			}

			// Local URL kontrolü yap
			if (Url.IsLocalUrl(returnUrl))
			{
				return Redirect(returnUrl);
			}
			else
			{
				// Güvenlik için sadece local URL'lere izin ver
				return RedirectToAction("Index", "Home");
			}
		}

		// API metodları (AJAX çağrıları için)
		[HttpPost]
		public async Task<IActionResult> CheckUserAccess([FromBody] AccessCheckRequest request)
		{
			var userId = HttpContext.Session.GetUserId();
			if (!userId.HasValue)
				return Json(new { hasAccess = false, message = "Oturum bulunamadı" });

			try
			{
				var hasPermission = await _userService.HasPermissionAsync(userId.Value, request.Module, request.Action);
				return Json(new { hasAccess = hasPermission });
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Yetki kontrolü hatası");
				return Json(new { hasAccess = false, message = "Yetki kontrol edilemedi" });
			}
		}

		[HttpGet]
		public IActionResult AccessDenied()
		{
			return View();
		}

		[HttpGet]
		public async Task<IActionResult> GetUserInfo()
		{
			var userId = HttpContext.Session.GetUserId();
			if (!userId.HasValue)
				return Json(new { success = false });

			try
			{
				var user = await _userService.GetUserByIdAsync(userId.Value);
				if (user == null)
					return Json(new { success = false });

				return Json(new
				{
					success = true,
					user = new
					{
						user.Id,
						user.UserName,
						user.Email,
						user.FullName,
						user.ProfileImage,
						RoleName = user.Role?.RoleName
					}
				});
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Kullanıcı bilgileri alınırken hata");
				return Json(new { success = false });
			}
		}
	}

	public class AccessCheckRequest
	{
		public string Module { get; set; }
		public string Action { get; set; }
	}
}