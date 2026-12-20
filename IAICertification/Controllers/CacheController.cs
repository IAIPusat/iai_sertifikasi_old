// IAICertification, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null
// IAICertification.Controllers.CacheController
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using IAICertification.Controllers;
using IAICertification.Models;
using IAICertification.Repositories;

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
		List<LoginExam> loginExams = loginExamRepository.Get((LoginExam x) => x.MemberId == email).ToList();
		foreach (LoginExam item in loginExams)
		{
			loginExamRepository.Delete(item);
		}
		return ResponseJson("success", "Login exam has been reset. Please try to login again");
	}
}
