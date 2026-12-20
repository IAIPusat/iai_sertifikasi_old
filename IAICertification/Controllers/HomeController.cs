// IAICertification, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null
// IAICertification.Controllers.HomeController
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Extensions;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.Home;
using IAICertification.WebServices;

public class HomeController : Controller
{
	private PaymentWebService paymentWebService;

	private CaseMakingRepository caseMakingRepository;

	private ExamCorrectorRepository examCorrectorRepository;

	private ExamReportRepository examReportRepository;

	private ExamScheduleRegistrationRepository examScheduleRegistrationRepository;

	private ExamScheduleRepository examScheduleRepository;

	private LoginExamRepository loginExamRepository;

	private ExamCaseRepository examCaseRepository;

	private CaseSettingRepository caseSettingRepository;

	private ExamScoreRepository examScoreRepository;

	private ExamResultRepository examResultRepository;

	public HomeController()
	{
		paymentWebService = PaymentWebService.GetInstance();
		caseMakingRepository = CaseMakingRepository.GetInstance();
		examCorrectorRepository = ExamCorrectorRepository.GetInstance();
		examReportRepository = ExamReportRepository.GetInstance();
		examScheduleRegistrationRepository = ExamScheduleRegistrationRepository.GetInstance();
		examScheduleRepository = ExamScheduleRepository.GetInstance();
		loginExamRepository = LoginExamRepository.GetInstance();
		examCaseRepository = ExamCaseRepository.GetInstance();
		caseSettingRepository = CaseSettingRepository.GetInstance();
		examScoreRepository = ExamScoreRepository.GetInstance();
		examResultRepository = ExamResultRepository.GetInstance();
	}

	public ActionResult Index()
	{
		return RedirectToAction("Member");
	}

	[AuthorizeUser(Type = "Admin")]
	public ActionResult Admin()
	{
		DateTime start = DateTime.Now;
		DateTime end = start.AddDays(10.0);
		AdminViewModel adminViewModel = new AdminViewModel();
		adminViewModel.CaseMakingCount = caseMakingRepository.GetCaseMakerDetail((CaseMakerDetail x) => x.EndDate >= start && x.EndDate <= end).Count();
		adminViewModel.CaseReviewCount = caseMakingRepository.GetCaseReviewerDetail((CaseReviewerDetail x) => x.EndDate >= start && x.EndDate <= end).Count();
		adminViewModel.ExamMarkingCount = examCorrectorRepository.Get((ExamCorrector x) => x.Deadline.HasValue && x.Deadline >= start && x.Deadline <= end).Count();
		adminViewModel.ExamProctorCount = examReportRepository.Get((ExamReport x) => x.Description == null && x.Details == null && x.ExamScheduleLocationInvigilator.ExamScheduleLocation.ExamSchedule.ExamDate == start).Count();
		AdminViewModel data = adminViewModel;
		return View(data);
	}

	[AuthorizeUser(Type = "Admin")]
	public ActionResult CaseMaking()
	{
		DateTime start = DateTime.Now;
		DateTime end = start.AddDays(10.0);
		base.Session[Key.CASE_MAKER_DETAIL] = caseMakingRepository.GetCaseMakerDetail((CaseMakerDetail x) => x.EndDate >= start && x.EndDate <= end).ToList();
		return RedirectToAction("Tracking", "CaseMaking");
	}

	[AuthorizeUser(Type = "Admin")]
	public ActionResult CaseReview()
	{
		DateTime start = DateTime.Now;
		DateTime end = start.AddDays(10.0);
		base.Session[Key.CASE_REVIEWER_DETAIL] = caseMakingRepository.GetCaseReviewerDetail((CaseReviewerDetail x) => x.EndDate >= start && x.EndDate <= end).ToList();
		return RedirectToAction("ReviewTracking", "CaseMaking");
	}

	[AuthorizeUser(Type = "Admin")]
	public ActionResult ExamMarking()
	{
		DateTime start = DateTime.Now;
		DateTime end = start.AddDays(10.0);
		base.Session[Key.EXAM_RESULT_TRACKING] = (from x in examCorrectorRepository.Get((ExamCorrector x) => x.Deadline.HasValue && x.Deadline >= start && x.Deadline <= end)
												  select x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule).Distinct().ToList();
		return RedirectToAction("Tracking", "Marking");
	}

	[AuthorizeUser(Type = "Admin")]
	public ActionResult ExamProctor()
	{
		DateTime start = DateTime.Now;
		DateTime end = start.AddDays(10.0);
		base.Session[Key.REPORT_TRACKING] = (from x in examReportRepository.Get((ExamReport x) => x.Description == null && x.Details == null && x.ExamScheduleLocationInvigilator.ExamScheduleLocation.ExamSchedule.ExamDate == start)
											 select x.ExamScheduleLocationInvigilator.ExamScheduleLocation.ExamSchedule).ToList();
		return RedirectToAction("Tracking", "ExamReport");
	}

	[AuthorizeUser(Type = "Member")]
	public async Task<ActionResult> Member()
	{
		Member member = (Member)base.Session[Key.MEMBER];
		string memberId = member.Id;
		DateTime endRangeDate = DateTime.Now.AddMinutes(15.0);
		TimeSpan timeOfDay = DateTime.Now.TimeOfDay;
		short status = 4;
		List<ExamScheduleRegistrationDetail> examRegisDetails = (from esrd in examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail esrd) => esrd.ExamScheduleRegistration.MemberId == member.Id && esrd.ExamScheduleLocation.ExamSchedule.ExamDate == ((DateTime)endRangeDate).Date && esrd.ExamScheduleLocation.ExamSchedule.StartTime <= ((DateTime)endRangeDate).TimeOfDay && esrd.ExamLogs.Where((ExamLog y) => y.StatusId == status).Count() <= 0)
																 where esrd.ExamScheduleLocation.ExamSchedule.GetRealEndTime(member.Id) >= timeOfDay
																 select esrd).ToList();
		if (examRegisDetails.Where((ExamScheduleRegistrationDetail x) => x.ExamScheduleVerifications.Count() > 0 && x.ExamScheduleVerifications.LastOrDefault().Approved == 1).Count() > 0)
		{
			base.Session["IN EXAM"] = "EXAM";
			if (loginExamRepository.Get((LoginExam x) => x.MemberId == memberId).Count() <= 0)
			{
				base.Session["ALREADY EXAM"] = null;
				string token = base.Session.SessionID;
				LoginExam loginExam = new LoginExam();
				loginExam.MemberId = member.Id;
				loginExam.Token = token;
				loginExam.Expire = DateTime.Now.AddMinutes(base.Session.Timeout);
				loginExamRepository.Add(loginExam);
			}
			return RedirectToAction("Intro", "Exam");
		}
		base.Session["IN EXAM"] = null;
		base.Session["ALREADY EXAM"] = null;
		DeviceTransferHistoryRepository.GetInstance().ResolveOpenForMember(memberId, DateTime.Now);
		foreach (LoginExam item in loginExamRepository.Get((LoginExam x) => x.MemberId == memberId).ToList())
		{
			loginExamRepository.Delete(item);
		}
		DateTime now = DateTime.Now.Date;
		DateTime end = DateTime.Now.Date.AddDays(14.0);
		MemberViewModel memberViewModel = new MemberViewModel();
		memberViewModel.MemberName = member.Name;
		memberViewModel.RegisteredExamSchedule = (from x in examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleRegistration.MemberId == member.Id && x.ExamScheduleVerifications.Count() > 0 && x.ExamScheduleVerifications.OrderByDescending((ExamScheduleVerification y) => y.Date).FirstOrDefault().Approved == 1)
												  select x.ExamScheduleLocation).Count();
		memberViewModel.PassedExamSchedule = (from x in examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleRegistration.MemberId == member.Id && x.ExamScheduleVerifications.Count() > 0 && x.ExamScheduleVerifications.OrderByDescending((ExamScheduleVerification y) => y.Date).FirstOrDefault().Approved == 1 && x.Yudisiums.Count() > 0 && x.Yudisiums.OrderByDescending((Yudisium y) => y.Date).FirstOrDefault().Approved == 1)
											  where IsPass(x.ExamScheduleLocation.ExamScheduleId, x.ExamScheduleRegistration.MemberId) == "Lulus"
											  select x.ExamScheduleLocation).Count();
		memberViewModel.FailedExamSchedule = (from x in examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleRegistration.MemberId == member.Id && x.ExamScheduleVerifications.Count() > 0 && x.ExamScheduleVerifications.OrderByDescending((ExamScheduleVerification y) => y.Date).FirstOrDefault().Approved == 1 && x.Yudisiums.Count() > 0 && x.Yudisiums.OrderByDescending((Yudisium y) => y.Date).FirstOrDefault().Approved == 1)
											  where IsPass(x.ExamScheduleLocation.ExamScheduleId, x.ExamScheduleRegistration.MemberId) == "Belum Lulus"
											  select x.ExamScheduleLocation).Count();
		memberViewModel.ScheduledExamSchedule = (from x in examScheduleRepository.GetLocations((ExamScheduleLocation x) => x.ExamSchedule.ExamDate > now && x.ExamSchedule.ExamDate <= end && x.ExamScheduleRegistrationDetails.Where((ExamScheduleRegistrationDetail y) => y.ExamScheduleRegistration.MemberId == memberId).Count() <= 0)
												 where examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail y) => y.ExamScheduleRegistration.MemberId == memberId && y.ExamScheduleLocation.ExamSchedule.CourseId == x.ExamSchedule.CourseId && y.ExamScheduleLocation.ExamSchedule.ExamDate >= DateTime.Now).Count() <= 0
												 select x.ExamSchedule).Distinct().Sum((ExamSchedule x) => x.ExamScheduleLocations.Count() * x.Course.Certification.CertificationMembershipTypes.Count());
		memberViewModel.CloseExamSchedule = (from x in examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleRegistration.MemberId == member.Id && x.ExamScheduleVerifications.Count() > 0 && x.ExamScheduleVerifications.OrderByDescending((ExamScheduleVerification y) => y.Date).FirstOrDefault().Approved == 1)
											 where x.ExamScheduleLocation.ExamSchedule.ExamDate.Add(x.ExamScheduleLocation.ExamSchedule.StartTime) >= DateTime.Now && x.ExamScheduleLocation.ExamSchedule.ExamDate.Add(x.ExamScheduleLocation.ExamSchedule.StartTime) <= DateTime.Now.AddDays(7.0)
											 orderby x.ExamScheduleLocation.ExamSchedule.ExamDate.Add(x.ExamScheduleLocation.ExamSchedule.StartTime)
											 select x).FirstOrDefault();
		memberViewModel.Request = base.Request;
		MemberViewModel data = memberViewModel;
		return View(data);
	}

	[AuthorizeUser(Type = "Member")]
	public string IsPass(int scheduleId, string memberId)
	{
		ExamResult examResult = (from x in examResultRepository.Get((ExamResult x) => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId)
								 orderby x.Id
								 select x).LastOrDefault();
		if (examResult == null)
		{
			return "N/A";
		}
		if (examResult.IsPass != 1)
		{
			return "Belum Lulus";
		}
		return "Lulus";
	}

	[AuthorizeUser(Type = "Member")]
	public string GetScore(int scheduleId, string memberId)
	{
		ExamResult examResult = (from x in examResultRepository.Get((ExamResult x) => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId)
								 orderby x.Id
								 select x).LastOrDefault();
		if (examResult == null)
		{
			return "N/A";
		}
		return examResult.TotalScore.ToString();
	}

	[AuthorizeUser(Type = "Tutor")]
	public ActionResult Tutor()
	{
		User u = (User)base.Session[Key.TUTOR];
		if (u.UserTypeDetails.Where((UserTypeDetail x) => x.UserType.Name.ToLower() == "pembuat soal").Count() > 0)
		{
			return RedirectToAction("CaseMaking", "CaseMaking");
		}
		if (u.UserTypeDetails.Where((UserTypeDetail x) => x.UserType.Name.ToLower() == "korektor").Count() > 0)
		{
			return RedirectToAction("Index", "Marking");
		}
		if (u.UserTypeDetails.Where((UserTypeDetail x) => x.UserType.Name.ToLower() == "pengawas ujian").Count() > 0)
		{
			return RedirectToAction("Index", "ExamReport");
		}
		return View();
	}

	[AuthorizeUser(Type = "Reviewer")]
	public ActionResult Reviewer()
	{
		return RedirectToAction("CaseReview", "CaseMaking");
	}

	[AuthorizeUser(Type = "Admin")]
	public async Task<ActionResult> Remove(string code, string name)
	{
		string status = (await paymentWebService.DeletePayment(base.Request, code, name)).ToString();
		return Content(status);
	}
}
