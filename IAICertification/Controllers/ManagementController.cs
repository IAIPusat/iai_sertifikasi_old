using System.Web.Mvc;

namespace IAICertification.Controllers
{

	public class ManagementController : BaseController
	{
		public ActionResult Index()
		{
			return RedirectToAction("Admin", "Auth");
		}
	}
}