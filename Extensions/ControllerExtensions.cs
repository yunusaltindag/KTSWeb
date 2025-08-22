using KTSWeb.Helpers;
using Microsoft.AspNetCore.Mvc;

namespace KTSWeb.Extensions
{
	public static class ControllerExtensions
	{
		public static void SetCurrentUser(this Controller controller)
		{
			var session = controller.HttpContext.Session;

			if (session.IsUserLoggedIn())
			{
				controller.ViewData["CurrentUserId"] = session.GetUserId();
				controller.ViewData["CurrentUserName"] = session.GetUserName();
				controller.ViewData["CurrentUserFullName"] = session.GetFullName();
				controller.ViewData["CurrentUserEmail"] = session.GetEmail();
				controller.ViewData["CurrentUserRoleId"] = session.GetRoleId();
				controller.ViewData["CurrentUserRoleName"] = session.GetRoleName();
				controller.ViewData["CurrentUserProfileImage"] = session.GetProfileImage();
				controller.ViewData["IsLoggedIn"] = true;
			}
			else
			{
				controller.ViewData["IsLoggedIn"] = false;
			}
		}
	}
}
