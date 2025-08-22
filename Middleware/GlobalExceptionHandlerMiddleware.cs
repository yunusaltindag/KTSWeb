using KTSWeb.Exceptions;
using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Text.Json;
using ValidationException = KTSWeb.Exceptions.ValidationException;

namespace KTSWeb.Middleware
{
	using Microsoft.AspNetCore.Diagnostics;
	using System.Net;

	namespace KTSWeb.Middleware
	{
		// Global Exception Handler Middleware
		public class GlobalExceptionHandlerMiddleware
		{
			private readonly RequestDelegate _next;
			private readonly ILogger<GlobalExceptionHandlerMiddleware> _logger;

			public GlobalExceptionHandlerMiddleware(RequestDelegate next, ILogger<GlobalExceptionHandlerMiddleware> logger)
			{
				_next = next;
				_logger = logger;
			}

			public async Task InvokeAsync(HttpContext context)
			{
				try
				{
					await _next(context);
				}
				catch (Exception ex)
				{
					_logger.LogError(ex, "Beklenmeyen bir hata oluştu: {Message}", ex.Message);
					await HandleExceptionAsync(context, ex);
				}
			}

			private async Task HandleExceptionAsync(HttpContext context, Exception exception)
			{
				context.Response.ContentType = "application/json";

				var response = new ErrorResponse();

				switch (exception)
				{
					case ValidationException validationEx:
						response.StatusCode = (int)HttpStatusCode.BadRequest;
						response.Message = "Doğrulama hatası oluştu";
						response.Details = validationEx.Message;
						break;

					case UnauthorizedAccessException:
						response.StatusCode = (int)HttpStatusCode.Unauthorized;
						response.Message = "Bu işlem için yetkiniz bulunmuyor";
						break;

					case FileNotFoundException:
						response.StatusCode = (int)HttpStatusCode.NotFound;
						response.Message = "Aranan dosya bulunamadı";
						break;

					case ArgumentException argEx:
						response.StatusCode = (int)HttpStatusCode.BadRequest;
						response.Message = "Geçersiz parametre";
						response.Details = argEx.Message;
						break;

					case InvalidOperationException:
						response.StatusCode = (int)HttpStatusCode.BadRequest;
						response.Message = "İşlem şu anda gerçekleştirilemez";
						break;

					case TimeoutException:
						response.StatusCode = (int)HttpStatusCode.RequestTimeout;
						response.Message = "İşlem zaman aşımına uğradı";
						break;

					default:
						response.StatusCode = (int)HttpStatusCode.InternalServerError;
						response.Message = "Beklenmeyen bir hata oluştu";
						response.Details = "Lütfen daha sonra tekrar deneyin";
						break;
				}

				context.Response.StatusCode = response.StatusCode;

				// AJAX istekleri için JSON döndür
				if (IsAjaxRequest(context.Request))
				{
					await context.Response.WriteAsync(System.Text.Json.JsonSerializer.Serialize(response));
				}
				else
				{
					// Normal sayfa istekleri için hata sayfasına yönlendir
					context.Response.Redirect($"/Error?statusCode={response.StatusCode}&message={Uri.EscapeDataString(response.Message)}");
				}
			}

			private static bool IsAjaxRequest(HttpRequest request)
			{
				return request.Headers["X-Requested-With"] == "XMLHttpRequest" ||
					   request.Headers.Accept.ToString().Contains("application/json");
			}
		}
		// Error Response Model
		public class ErrorResponse
		{
			public int StatusCode { get; set; }
			public string Message { get; set; }
			public string? Details { get; set; }
			public DateTime Timestamp { get; set; } = DateTime.Now;
		}

		// Extension method
		public static class GlobalExceptionHandlerExtensions
		{
			public static IApplicationBuilder UseGlobalExceptionHandler(this IApplicationBuilder builder)
			{
				return builder.UseMiddleware<GlobalExceptionHandlerMiddleware>();
			}
		}

		public class ValidationException : Exception
		{
			public ValidationException(string message) : base(message) { }
			public ValidationException(string message, Exception innerException) : base(message, innerException) { }
		}

		public class BusinessException : Exception
		{
			public BusinessException(string message) : base(message) { }
			public BusinessException(string message, Exception innerException) : base(message, innerException) { }
		}

	}
}