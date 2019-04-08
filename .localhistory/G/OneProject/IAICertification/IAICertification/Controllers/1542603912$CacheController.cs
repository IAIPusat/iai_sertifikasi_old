using IAICertification.Models;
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
        public ActionResult Clear()
        {
            DatabaseRepository.RefreshInstance();

            return ResponseJson("success", "Cache has been clear. Please reload your web page.");
        }

        public ActionResult ClearLoginExam(string email)
        {
            LoginExamRepository loginExamRepository = LoginExamRepository.GetInstance();

            List<LoginExam> loginExams = loginExamRepository.Get(x => x.MemberId == email).ToList();
            foreach (var item in loginExams)
            {
                loginExamRepository.Delete(item);
            }

            return ResponseJson("success", "Login Exam has been reset. Please try to login again");
        }
    }
}