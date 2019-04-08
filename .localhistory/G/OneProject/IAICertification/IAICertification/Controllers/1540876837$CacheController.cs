using IAICertification.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace IAICertification.Controllers
{
    public class CacheController : BaseController
    {
        private DatabaseRepository databaseRepository;

        public CacheController()
        {
            databaseRepository = DatabaseRepository.GetInstance();
        }

        public ActionResult Clear()
        {
            databaseRepository = 

            return View();
        }
    }
}