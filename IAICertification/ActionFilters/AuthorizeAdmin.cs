// IAICertification, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null
// IAICertification.ActionFilters.AuthorizeAdmin
using System.Web.Mvc;
using System.Web.Routing;
using IAICertification.Constants;
using IAICertification.Helpers;

namespace IAICertification.ActionFilters
{
	public class AuthorizeAdmin : ActionFilterAttribute
	{
		public override void OnActionExecuting(ActionExecutingContext filterContext)
		{
			string httpMethod = filterContext.HttpContext.Request.HttpMethod.ToLower();
			if (filterContext.HttpContext.Session[Key.ADMIN] == null)
			{
				if (httpMethod == "get")
				{
					filterContext.Result = new RedirectToRouteResult(new RouteValueDictionary(new
					{
						controller = "Auth",
						action = "Admin"
					}));
				}
				else if (httpMethod == "post")
				{
					JSONHelper helper = JSONHelper.GetInstance();
					ContentResult response = new ContentResult
					{
						Content = helper.Serialize(new
						{
							status = "redirect",
							message = "/Auth/Admin"
						}),
						ContentType = "application/json"
					};
					filterContext.Result = response;
				}
			}
			base.OnActionExecuting(filterContext);
		}
	}
}