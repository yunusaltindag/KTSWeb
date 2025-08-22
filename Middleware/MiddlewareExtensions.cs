using KTSWeb.Middleware.KTSWeb.Middleware;

namespace KTSWeb.Middleware
{
	public static class MiddlewareExtensions
	{
		public static IApplicationBuilder UseAuthMiddleware(this IApplicationBuilder builder)
		{
			return builder.UseMiddleware<AuthMiddleware>();
		}

		public static IApplicationBuilder UseGlobalExceptionHandler(this IApplicationBuilder builder)
		{
			return builder.UseMiddleware<GlobalExceptionHandlerMiddleware>();
		}
	}

}
