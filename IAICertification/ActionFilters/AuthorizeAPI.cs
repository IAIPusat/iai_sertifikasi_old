using IAICertification.WebServices;
using IAICertification.Constants;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;
using System.Web.Script.Serialization;
using IAICertification.Helpers;

namespace FrontEnd.ActionFilter
{
    public class AuthorizeAPI : ActionFilterAttribute
    {
        private string Action;

        public string Type
        {
            get { return Action; }
            set { Action = value == Key.TUTOR ? "Tutor" : (value == Key.REVIEWER ? "Reviewer" : "Authenticate"); }
        }

        public override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            string httpMethod = filterContext.HttpContext.Request.HttpMethod.ToLower();

            AuthWebService authWebService = AuthWebService.GetInstance();
            bool isAuthenticate = authWebService.GetMember(filterContext.HttpContext.Request) != null;

            if (!isAuthenticate)
            {
                if (httpMethod == "get")
                    filterContext.Result = new RedirectToRouteResult(new RouteValueDictionary(new { controller = "Auth", action = Action }));
                else if (httpMethod == "post")
                {
                    JSONHelper helper = JSONHelper.GetInstance();
                    ContentResult response = new ContentResult()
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