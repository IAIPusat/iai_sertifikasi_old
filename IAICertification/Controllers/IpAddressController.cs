using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace IAICertification.Controllers
{
    public class IpAddressController : BaseController
    {
        // GET: IpAddress
        public ActionResult Check()
        {
            string address = Request.UserHostAddress;

            return Content("Your Ip Gateway is " + address);
        }
    }
}