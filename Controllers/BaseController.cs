using Microsoft.AspNetCore.Mvc;
using KTSWeb.Exceptions;
using System.Text.Json;
using System.Diagnostics; // Activity için gerekli

namespace KTSWeb.Controllers
{
	public abstract class BaseController : Controller
	{
		protected readonly ILogger _logger;

		protected BaseController(ILogger logger)
		{
			_logger = logger;
		}

		#region Success Response Methods

		protected IActionResult SuccessJson(object? data = null, string message = "İşlem başarılı")
		{
			return Json(new
			{
				success = true,
				message = message,
				data = data,
				timestamp = DateTime.UtcNow
			});
		}

		protected IActionResult SuccessJson(string message)
		{
			return SuccessJson(null, message);
		}

		#endregion

		#region Error Response Methods

		protected IActionResult ErrorJson(string message, int statusCode = 400, object? details = null)
		{
			Response.StatusCode = statusCode;
			return Json(new
			{
				success = false,
				error = new
				{
					Message = message,
					StatusCode = statusCode,
					Details = details,
					Type = "ApiError",
					Timestamp = DateTime.UtcNow
				}
			});
		}

		protected IActionResult ValidationErrorJson(Dictionary<string, List<string>> validationErrors)
		{
			Response.StatusCode = 400;
			return Json(new
			{
				success = false,
				error = new
				{
					Message = "Doğrulama hatası oluştu",
					StatusCode = 400,
					Type = "ValidationError",
					ValidationErrors = validationErrors,
					Timestamp = DateTime.UtcNow
				}
			});
		}

		protected IActionResult NotFoundJson(string message = "Kayıt bulunamadı")
		{
			return ErrorJson(message, 404);
		}

		protected IActionResult UnauthorizedJson(string message = "Bu işlem için yetkiniz bulunmuyor")
		{
			return ErrorJson(message, 403);
		}

		#endregion

		#region Exception Handling

		protected IActionResult HandleException(Exception ex, string defaultMessage = "İşlem başarısız")
		{
			_logger.LogError(ex, "Controller exception: {Message}", ex.Message);

			return ex switch
			{
				ValidationException validationEx => ValidationErrorJson(validationEx.ValidationErrors),
				BusinessLogicException businessEx => ErrorJson(businessEx.UserFriendlyMessage, 400),
				UnauthorizedAccessException => UnauthorizedJson(),
				KeyNotFoundException => NotFoundJson(),
				DatabaseException => ErrorJson("Veritabanı hatası oluştu", 500),
				_ => ErrorJson(defaultMessage, 500)
			};
		}

		protected async Task<IActionResult> TryExecuteAsync(Func<Task<IActionResult>> action, string defaultErrorMessage = "İşlem başarısız")
		{
			try
			{
				return await action();
			}
			catch (Exception ex)
			{
				return HandleException(ex, defaultErrorMessage);
			}
		}

		protected IActionResult TryExecute(Func<IActionResult> action, string defaultErrorMessage = "İşlem başarısız")
		{
			try
			{
				return action();
			}
			catch (Exception ex)
			{
				return HandleException(ex, defaultErrorMessage);
			}
		}

		#endregion

		#region Model State Helpers

		protected IActionResult ValidateModelState()
		{
			if (!ModelState.IsValid)
			{
				var errors = ModelState
					.Where(x => x.Value?.Errors.Count > 0)
					.ToDictionary(
						kvp => kvp.Key,
						kvp => kvp.Value?.Errors.Select(e => e.ErrorMessage).ToList() ?? new List<string>()
					);

				return ValidationErrorJson(errors);
			}

			return SuccessJson(); // Bu hiç kullanılmayacak ama return type için gerekli
		}

		protected bool IsValidModel()
		{
			return ModelState.IsValid;
		}

		protected void AddModelError(string key, string errorMessage)
		{
			ModelState.AddModelError(key, errorMessage);
		}

		#endregion

		#region TempData Helpers

		protected void SetSuccessMessage(string message)
		{
			TempData["SuccessMessage"] = message;
		}

		protected void SetErrorMessage(string message)
		{
			TempData["ErrorMessage"] = message;
		}

		protected void SetWarningMessage(string message)
		{
			TempData["WarningMessage"] = message;
		}

		protected void SetInfoMessage(string message)
		{
			TempData["InfoMessage"] = message;
		}

		#endregion

		#region Session Helpers

		protected int? GetCurrentUserId()
		{
			return HttpContext.Session.GetInt32("UserId");
		}

		protected string? GetCurrentUserName()
		{
			return HttpContext.Session.GetString("UserName");
		}

		protected bool IsUserLoggedIn()
		{
			return GetCurrentUserId().HasValue;
		}

		#endregion

		#region Request Helpers

		protected bool IsAjaxRequest()
		{
			return Request.Headers["X-Requested-With"] == "XMLHttpRequest" ||
				   Request.Headers["Content-Type"].ToString().Contains("application/json");
		}

		protected bool IsPostRequest()
		{
			return Request.Method.Equals("POST", StringComparison.OrdinalIgnoreCase);
		}

		protected string GetClientIpAddress()
		{
			string? ipAddress = Request.Headers["X-Forwarded-For"].FirstOrDefault();
			if (string.IsNullOrEmpty(ipAddress))
			{
				ipAddress = Request.Headers["X-Real-IP"].FirstOrDefault();
			}
			if (string.IsNullOrEmpty(ipAddress))
			{
				ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
			}
			return ipAddress ?? "Unknown";
		}

		#endregion

		#region Pagination Helpers

		protected IActionResult PaginatedJson<T>(IEnumerable<T> data, int page, int pageSize, int totalCount)
		{
			var totalPages = (int)Math.Ceiling((double)totalCount / pageSize);

			return Json(new
			{
				success = true,
				data = data,
				pagination = new
				{
					currentPage = page,
					pageSize = pageSize,
					totalCount = totalCount,
					totalPages = totalPages,
					hasNextPage = page < totalPages,
					hasPreviousPage = page > 1
				},
				timestamp = DateTime.UtcNow
			});
		}

		#endregion
	}

	// Extension methods for other controllers
	public static class ControllerExtensions
	{
		public static void SetFlashMessage(this Controller controller, string type, string message)
		{
			controller.TempData[$"{type}Message"] = message;
		}

		public static void SetSuccessFlash(this Controller controller, string message)
		{
			controller.SetFlashMessage("Success", message);
		}

		public static void SetErrorFlash(this Controller controller, string message)
		{
			controller.SetFlashMessage("Error", message);
		}

		public static void SetWarningFlash(this Controller controller, string message)
		{
			controller.SetFlashMessage("Warning", message);
		}

		public static void SetInfoFlash(this Controller controller, string message)
		{
			controller.SetFlashMessage("Info", message);
		}

		public static bool HasValidationErrors(this Controller controller)
		{
			return !controller.ModelState.IsValid;
		}

		public static Dictionary<string, List<string>> GetValidationErrors(this Controller controller)
		{
			return controller.ModelState
				.Where(x => x.Value?.Errors.Count > 0)
				.ToDictionary(
					kvp => kvp.Key,
					kvp => kvp.Value?.Errors.Select(e => e.ErrorMessage).ToList() ?? new List<string>()
				);
		}
	}
}