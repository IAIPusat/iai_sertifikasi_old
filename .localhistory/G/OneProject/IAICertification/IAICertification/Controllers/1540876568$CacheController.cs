using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace IAICertification.Controllers
{
    public class CacheController : BaseController
    {
        // GET: Cache
        public ActionResult Clear()
        {
            return View();
        }
    }
}