using System.Web.Mvc;
using System.Web.Routing;

namespace IAICertification
{

	public class RouteConfig
	{
		public static void RegisterRoutes(RouteCollection routes)
		{
			routes.IgnoreRoute("{resource}.axd/{*pathInfo}");
			routes.MapRoute("Member", "Member/{action}", new
			{
				controller = "Member",
				action = "Member"
			});
			routes.MapRoute("Tutor", "Tutor/{action}", new
			{
				controller = "Tutor",
				action = "Tutor"
			});
			routes.MapRoute("Reviewer", "Reviewer/{action}", new
			{
				controller = "Reviewer",
				action = "Reviewer"
			});
			routes.MapRoute("Default", "{controller}/{action}/{id}", new
			{
				controller = "Home",
				action = "Index",
				id = UrlParameter.Optional
			});
		}
	}
}