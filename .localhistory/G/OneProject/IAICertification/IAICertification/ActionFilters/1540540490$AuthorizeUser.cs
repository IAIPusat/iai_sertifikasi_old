using IAICertification.Constants;
using IAICertification.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;
using System.Web.Script.Serialization;

namespace IAICertification.ActionFilters
{
    public class AuthorizeUser : ActionFilterAttribute
    {
        private string Action;

        public string Type
        {
            get { return Action; }
            set { Action = value; }
        }

        public override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            string httpMethod = filterContext.HttpContext.Request.HttpMethod.ToLower();

            bool isAuthenticate = false;
            string[] role = Action.Split('|');

            foreach (var item in role)
            {
                if (item.Equals("Admin"))
                {
                    isAuthenticate = isAuthenticate || filterContext.HttpContext.Session[Key.ADMIN] != null;
                }
                else
                {
                    isAuthenticate = isAuthenticate || 
                        (filterContext.HttpContext.Session[Key.USER] != null && filterContext.HttpContext.Session[Key.LOGIN_TYPE].ToString() == Action);
                }
            }

            if (Action == null || Action == "") {
                isAuthenticate = filterContext.HttpContext.Session[Key.ADMIN] != null
                                        || filterContext.HttpContext.Session[Key.USER] != null;
            }
            else
                isAuthenticate = filterContext.HttpContext.Session[Action] != null;

            if (!isAuthenticate)
            {
                if (httpMethod == "get")
                    filterContext.Result = new RedirectToRouteResult(new RouteValueDictionary(new { controller = "Auth", action = "Logout" }));
                else if (httpMethod == "post")
                {
                    JSONHelper helper = JSONHelper.GetInstance();
                    ContentResult response = new ContentResult()
                    {
                        Content = helper.Serialize(new
                        {
                            status = "redirect",
                            message = "/Auth/Logout"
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