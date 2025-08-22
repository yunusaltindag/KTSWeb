using KTSWeb.Helpers;
using KTSWeb.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace KTSWeb.Attributes
{
	[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
	public class RequirePermissionAttribute : Attribute, IAsyncAuthorizationFilter
	{
		public string Module { get; set; }
		public string Action { get; set; }

		public RequirePermissionAttribute(string module, string action)
		{
			Module = module;
			Action = action;
		}

		public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
		{
			var session = context.HttpContext.Session;
			var userId = session.GetUserId();

			if (!userId.HasValue)
			{
				context.Result = new RedirectToActionResult("Login", "Auth", null);
				return;
			}

			var userService = context.HttpContext.RequestServices.GetRequiredService<IUserService>();
			var hasPermission = await userService.HasPermissionAsync(userId.Value, Module, Action);

			if (!hasPermission)
			{
				if (context.HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
				{
					context.Result = new JsonResult(new { success = false, message = "Bu işlem için yetkiniz bulunmuyor!" });
				}
				else
				{
					context.Result = new RedirectToActionResult("AccessDenied", "Auth", null);
				}
			}
		}
	}

}
