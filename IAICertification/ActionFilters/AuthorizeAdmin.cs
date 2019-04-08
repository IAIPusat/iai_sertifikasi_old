using IAICertification.Constants;
using IAICertification.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;

namespace IAICertification.ActionFilters
{
    public class AuthorizeAdmin : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            string httpMethod = filterContext.HttpContext.Request.HttpMethod.ToLower();
            bool isAuthenticate = filterContext.HttpContext.Session[Key.ADMIN] != null;

            if (!isAuthenticate)
            {
                if (httpMethod == "get")
                    filterContext.Result = new RedirectToRouteResult(new RouteValueDictionary(new { controller = "Auth", action = "Admin" }));
                else if (httpMethod == "post")
                {
                    JSONHelper helper = JSONHelper.GetInstance();
                    ContentResult response = new ContentResult()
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