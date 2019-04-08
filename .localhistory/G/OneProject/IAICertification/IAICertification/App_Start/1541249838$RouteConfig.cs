using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;

namespace IAICertification
{
    public class RouteConfig
    {
        public static void RegisterRoutes(RouteCollection routes)
        {
            routes.IgnoreRoute("{resource}.axd/{*pathInfo}");


            routes.MapRoute(
                name: "Tutor",
                url: "Tutor/{action}",
                defaults: new { controller = "Tutor", action = "Tutor" }
            );

            routes.MapRoute(
                name: "Reviewer",
                url: "Reviewer/{action}",
                defaults: new { controller = "Reviewer", action = "Reviewer" }
            );

            routes.MapRoute(
                name: "Member",
                url: "Member/{action}",
                defaults: new { controller = "Member", action = "Member" }
            );

            routes.MapRoute(
                name: "Default",
                url: "{controller}/{action}/{id}",
                defaults: new { controller = "Home", action = "Index", id = UrlParameter.Optional }
            );
        }
    }
}
