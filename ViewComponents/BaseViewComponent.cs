using KTSWeb.Helpers;
using Microsoft.AspNetCore.Mvc;

namespace KTSWeb.ViewComponents
{
	public abstract class BaseViewComponent : ViewComponent
	{
		protected int? CurrentUserId => HttpContext.Session.GetUserId();
		protected string CurrentUserName => HttpContext.Session.GetUserName();
		protected string CurrentUserFullName => HttpContext.Session.GetFullName();
		protected bool IsLoggedIn => HttpContext.Session.IsUserLoggedIn();
	}

}
