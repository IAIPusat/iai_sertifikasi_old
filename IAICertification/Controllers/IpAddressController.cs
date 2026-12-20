using System.Web.Mvc;

namespace IAICertification.Controllers
{
	public class IpAddressController : BaseController
	{
		public ActionResult Check()
		{
			string address = base.Request.UserHostAddress;
			return Content("Your Ip Gateway is " + address);
		}
	}
}
