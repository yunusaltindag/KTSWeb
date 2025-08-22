using KTSWeb.Services;

namespace KTSWeb.Middleware
{
	public class AuthMiddleware
	{
		private readonly RequestDelegate _next;
		private readonly ILogger<AuthMiddleware> _logger;

		// Kimlik doğrulama gerektirmeyen sayfalar
		private readonly string[] _publicPaths = {
			"/auth/login",
			"/auth/logout",
			"/home/error",
			"/home/index",
			"/home/privacy",
			"/",
			"/favicon.ico"
		};

		// Static dosya uzantıları
		private readonly string[] _staticExtensions = {
			".css", ".js", ".png", ".jpg", ".jpeg", ".gif", ".ico",
			".svg", ".woff", ".woff2", ".ttf", ".eot", ".map"
		};

		public AuthMiddleware(RequestDelegate next, ILogger<AuthMiddleware> logger)
		{
			_next = next;
			_logger = logger;
		}

		public async Task InvokeAsync(HttpContext context)
		{
			var path = context.Request.Path.Value?.ToLower() ?? "";

			// Static dosyalar için doğrulama yapma
			if (IsStaticFile(path))
			{
				await _next(context);
				return;
			}

			// Public sayfalar için doğrulama yapma
			if (IsPublicPath(path))
			{
				await _next(context);
				return;
			}

			// Kullanıcı giriş yapmış mı kontrol et
			var userId = context.Session.GetInt32("UserId");
			if (!userId.HasValue)
			{
				// AJAX isteği ise JSON döndür
				if (IsAjaxRequest(context.Request))
				{
					context.Response.StatusCode = 401;
					context.Response.ContentType = "application/json";
					await context.Response.WriteAsync(@"{""success"": false, ""message"": ""Oturum süresi dolmuş"", ""redirect"": ""/Auth/Login""}");
					return;
				}

				// Normal istek ise login sayfasına yönlendir
				var returnUrl = context.Request.Path + context.Request.QueryString;
				context.Response.Redirect($"/Auth/Login?returnUrl={Uri.EscapeDataString(returnUrl)}");
				return;
			}

			// Yetki kontrolü (sadece belirli controller/action'lar için)
			if (RequiresPermissionCheck(path))
			{
				var hasPermission = await CheckUserPermission(context, userId.Value);
				if (!hasPermission)
				{
					if (IsAjaxRequest(context.Request))
					{
						context.Response.StatusCode = 403;
						context.Response.ContentType = "application/json";
						await context.Response.WriteAsync(@"{""success"": false, ""message"": ""Bu işlem için yetkiniz bulunmuyor""}");
						return;
					}

					context.Response.Redirect("/Auth/AccessDenied");
					return;
				}
			}

			await _next(context);
		}

		private bool IsStaticFile(string path)
		{
			return _staticExtensions.Any(ext => path.EndsWith(ext)) ||
				   path.StartsWith("/css/") ||
				   path.StartsWith("/js/") ||
				   path.StartsWith("/images/") ||
				   path.StartsWith("/uploads/") ||
				   path.StartsWith("/lib/");
		}

		private bool IsPublicPath(string path)
		{
			// Tam eşleşme kontrolü
			if (_publicPaths.Contains(path))
				return true;

			// Başlangıç kontrolü
			return _publicPaths.Any(publicPath =>
				path.StartsWith(publicPath) ||
				path.StartsWith(publicPath.TrimEnd('/')));
		}

		private bool IsAjaxRequest(HttpRequest request)
		{
			return request.Headers["X-Requested-With"] == "XMLHttpRequest" ||
				   request.Headers["Content-Type"].ToString().Contains("application/json") ||
				   request.Path.Value?.Contains("/api/") == true;
		}

		private bool RequiresPermissionCheck(string path)
		{
			// Yetki kontrolü gerektiren controller/action'ları belirle
			var restrictedPaths = new[]
			{
				"/user/create",
				"/user/edit",
				"/user/delete",
				"/role/create",
				"/role/edit",
				"/role/delete",
				"/ayar/",
				"/stok/delete",
				"/cari/delete",
				"/kasa/delete"
			};

			return restrictedPaths.Any(restrictedPath => path.Contains(restrictedPath));
		}

		private async Task<bool> CheckUserPermission(HttpContext context, int userId)
		{
			try
			{
				var userService = context.RequestServices.GetService<IUserService>();
				if (userService == null) return true; // Service yoksa izin ver

				var path = context.Request.Path.Value?.ToLower() ?? "";
				var method = context.Request.Method.ToUpper();

				// Path'den modül ve action'ı çıkar
				var pathParts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
				if (pathParts.Length < 2) return true;

				var controller = pathParts[0];
				var action = pathParts.Length > 1 ? pathParts[1] : "";

				// Controller'ı modül adına çevir
				var module = controller switch
				{
					"stok" => "Stok",
					"cari" => "Cari",
					"satis" => "Satis",
					"alis" => "Alis",
					"kasa" => "Kasa",
					"rapor" => "Raporlar",
					"ayar" => "Ayarlar",
					"user" => "Kullanicilar",
					"role" => "Kullanicilar",
					"doviz" => "Doviz",
					_ => ""
				};

				if (string.IsNullOrEmpty(module)) return true;

				// Action'ı permission türüne çevir
				var permission = (action, method) switch
				{
					("create", "GET") or ("create", "POST") => "create",
					("edit", _) or ("update", _) => "edit",
					("delete", _) => "delete",
					("export", _) => "export",
					_ => "view"
				};

				return await userService.HasPermissionAsync(userId, module, permission);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Yetki kontrolü sırasında hata oluştu");
				return true; // Hata durumunda erişime izin ver
			}
		}
	}

	// Middleware'i kaydetmek için extension metodu
	public static class AuthMiddlewareExtensions
	{
		public static IApplicationBuilder UseAuthMiddleware(this IApplicationBuilder builder)
		{
			return builder.UseMiddleware<AuthMiddleware>();
		}
	}
}