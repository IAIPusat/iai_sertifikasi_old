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
                        (filterContext.HttpContext.Session[Key.USER] != null && filterContext.HttpContext.Session[Key.LOGIN_TYPE].ToString() == item);
                }
            }

            if (!isAuthenticate)
            {
                if (httpMethod == "get")
                {
                    if (role[0] == Key.ADMIN)
                    {
                        filterContext.Result = new RedirectToRouteResult(new RouteValueDictionary(new { controller = "Auth", action = "Admin" }));
                    }
                    else if (role[0] == Key.TUTOR)
                    {
                        filterContext.Result = new RedirectToRouteResult(new RouteValueDictionary(new { controller = "Auth", action = "Tutor" }));
                    }
                    else if (role[0] == Key.REVIEWER)
                    {
                        filterContext.Result = new RedirectToRouteResult(new RouteValueDictionary(new { controller = "Auth", action = "Reviewer" }));
                    }
                    else
                    {
                        filterContext.Result = new RedirectToRouteResult(new RouteValueDictionary(new { controller = "Auth", action = "Member" }));
                    }
                }
                else if (httpMethod == "post")
                {
                    JSONHelper helper = JSONHelper.GetInstance();

                    JavaScriptResult response = new JavaScriptResult();
                    string url = "";
                    if (role[0] == Key.ADMIN)
                    {
                        url = "/Auth/Admin";
                    }
                    else if (role[0] == Key.TUTOR)
                    {
                        url = "/Auth/Tutor";
                    }
                    else if (role[0] == Key.REVIEWER)
                    {
                        url = "/Auth/Reviewer";
                    }
                    else
                    {
                        url = "/Auth/Member";
                    }

                    response.Script = "window.location.href = \"sertifikasi.iaiglobal.or.id" + url + "\"";
                    response.ExecuteResult(filterContext);
                    //ContentResult response = new ContentResult()
                    //{
                    //    Content = helper.Serialize(new
                    //    {
                    //        status = "Error (401)",
                    //        message = "Authentication or Authorization Failed. Please make sure you have permission or do login again."
                    //    }),
                    //    ContentType = "application/json"
                    //};
                    //filterContext.Result = response;
                }
            }
            else
            {
                if (httpMethod == "get")
                {
                    if (filterContext.HttpContext.Session[Key.LOGIN_TYPE] != null
                        && filterContext.HttpContext.Session[Key.LOGIN_TYPE].ToString() == Key.MEMBER 
                        && filterContext.HttpContext.Session["IN EXAM"] != null
                        && !filterContext.HttpContext.Request.Url.ToString().ToLower().Contains("/exam/"))
                    {
                        filterContext.Result = new RedirectToRouteResult(new RouteValueDictionary(new { controller = "Exam", action = "Intro" }));
                    }
                }
                else if (httpMethod == "post")
                {
                    if (filterContext.HttpContext.Session[Key.LOGIN_TYPE] != null
                        && filterContext.HttpContext.Session[Key.LOGIN_TYPE].ToString() == Key.MEMBER 
                        && filterContext.HttpContext.Session["IN EXAM"] != null
                        && !filterContext.HttpContext.Request.Url.ToString().ToLower().Contains("/exam/"))
                    {
                        JavaScriptResult response = new JavaScriptResult();
                        string url = "/Exam/Intro";

                        response.Script = "window.location.href = \"sertifikasi.iaiglobal.or.id" + url + "\"";
                        response.ExecuteResult(filterContext);
                    }
                }
            }

            base.OnActionExecuting(filterContext);
        }
    }
}