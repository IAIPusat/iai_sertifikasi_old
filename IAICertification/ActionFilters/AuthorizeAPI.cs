// IAICertification, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null
// FrontEnd.ActionFilter.AuthorizeAPI
using System.Web.Mvc;
using System.Web.Routing;
using IAICertification.Constants;
using IAICertification.Helpers;
using IAICertification.WebServices;
namespace FrontEnd.ActionFilter

{
	public class AuthorizeAPI : ActionFilterAttribute
	{
		private string Action;

		public string Type
		{
			get
			{
				return Action;
			}
			set
			{
				Action = ((value == Key.TUTOR) ? "Tutor" : ((value == Key.REVIEWER) ? "Reviewer" : "Authenticate"));
			}
		}

		public override void OnActionExecuting(ActionExecutingContext filterContext)
		{
			string httpMethod = filterContext.HttpContext.Request.HttpMethod.ToLower();
			AuthWebService authWebService = AuthWebService.GetInstance();
			if (authWebService.GetMember(filterContext.HttpContext.Request) == null)
			{
				if (httpMethod == "get")
				{
					filterContext.Result = new RedirectToRouteResult(new RouteValueDictionary(new
					{
						controller = "Auth",
						action = Action
					}));
				}
				else if (httpMethod == "post")
				{
					JSONHelper helper = JSONHelper.GetInstance();
					ContentResult response = new ContentResult
					{
						Content = helper.Serialize(new
						{
							status = new
							{
								Code = 401,
								Message = "unauthorize"
							}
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