using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Extensions;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.Marking;
using IAICertification.WebServices;

namespace IAICertification.Controllers
{

	public class MarkingController : BaseController
	{
		private ExamCorrectorRepository examCorrectorRepository;

		private UserRepository userRepository;

		private ExamScheduleRegistrationRepository examScheduleRegistrationRepository;

		private ExamScoreRepository examScoreRepository;

		private ExamCaseRepository examCaseRepository;

		private ExamScheduleRepository examScheduleRepository;

		private CertificationRepository certificationRepository;

		private NotificationRepository notificationRepository;

		private EmailRepository emailRepository;

		private PeriodRepository periodRepository;

		private CourseRepository courseRepository;

		private ExamAnswerRepository examAnswerRepository;

		private MemberWebService memberWebService;

		public MarkingController()
		{
			certificationRepository = CertificationRepository.GetInstance();
			examCaseRepository = ExamCaseRepository.GetInstance();
			examScheduleRepository = ExamScheduleRepository.GetInstance();
			examCorrectorRepository = ExamCorrectorRepository.GetInstance();
			userRepository = UserRepository.GetInstance();
			examScoreRepository = ExamScoreRepository.GetInstance();
			examScheduleRegistrationRepository = ExamScheduleRegistrationRepository.GetInstance();
			notificationRepository = NotificationRepository.GetInstance();
			emailRepository = EmailRepository.GetInstance();
			periodRepository = PeriodRepository.GetInstance();
			courseRepository = CourseRepository.GetInstance();
			examAnswerRepository = ExamAnswerRepository.GetInstance();
			memberWebService = MemberWebService.GetInstance();
		}

		[AuthorizeUser(Type = "Tutor")]
		public User CurrUser()
		{
			return (User)base.Session[Key.TUTOR];
		}

		[AuthorizeUser(Type = "Admin")]
		public User CurrAdmin()
		{
			return (User)base.Session[Key.ADMIN];
		}

		[AuthorizeUser(Type = "Tutor")]
		public ActionResult Index()
		{
			base.Session["Marking Index View Model"] = null;
			IndexViewModel model = new IndexViewModel();
			int USERID = CurrUser().Id;
			model.Histories = new List<CorrectionHistory>();
			List<ExamSchedule> examSchedules = (from x in examCorrectorRepository.Get((ExamCorrector x) => x.CorrectorId == USERID)
												select x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule).Distinct().ToList();
			foreach (ExamSchedule sch in examSchedules)
			{
				List<string> listOfMemberIds = new List<string>();
				List<int> listOfRegDetailIds = new List<int>();
				DateTime deadline = DateTime.MinValue;
				foreach (ExamScheduleLocation loc in sch.ExamScheduleLocations)
				{
					foreach (ExamScheduleRegistrationDetail reg in loc.ExamScheduleRegistrationDetails)
					{
						if (reg.ExamScheduleVerifications.Where((ExamScheduleVerification x) => x.Approved == 1).FirstOrDefault() != null && !listOfMemberIds.Contains(reg.ExamScheduleRegistration.MemberId) && examCorrectorRepository.Get((ExamCorrector x) => x.CorrectorId == USERID && x.ExamScheduleRegistrationDetailId == reg.Id).Count() > 0)
						{
							listOfMemberIds.Add(reg.ExamScheduleRegistration.MemberId);
							listOfRegDetailIds.Add(reg.Id);
							deadline = reg.ExamCorrectors.Select((ExamCorrector x) => x.Deadline).Distinct().FirstOrDefault()
								.Value;
						}
					}
				}
				int numberOfExaminee = listOfMemberIds.Count();
				int numberOfCorrectionDone = 0;
				for (int i = 0; i < listOfMemberIds.Count(); i++)
				{
					string memId = listOfMemberIds[i];
					int regisDetailId = listOfRegDetailIds[i];
					ExamScheduleRegistrationDetail detail = examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.Id == regisDetailId).FirstOrDefault();
					bool essayDone = true;
					List<ExamCase> essayCase = detail.ExamCases.Where((ExamCase x) => x.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "isian").ToList();
					foreach (ExamCase c2 in essayCase)
					{
						if (examScoreRepository.Get((ExamScore x) => x.ExamCaseId == c2.Id && x.MemberId == memId && x.CorrectorId == USERID).Count() <= 0)
						{
							essayDone = false;
							break;
						}
					}
					bool casesDone = true;
					List<ExamCase> casesCase = detail.ExamCases.Where((ExamCase x) => x.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "kasus").ToList();
					foreach (ExamCase c in casesCase)
					{
						if (examScoreRepository.Get((ExamScore x) => x.ExamCaseId == c.Id && x.MemberId == memId && x.CorrectorId == USERID).Count() <= 0)
						{
							casesDone = false;
							break;
						}
					}
					if (essayDone && casesDone)
					{
						numberOfCorrectionDone++;
					}
				}
				CorrectionHistory history = new CorrectionHistory();
				history.ExamSchedule = sch;
				history.NumberOfCorrectionDone = numberOfCorrectionDone;
				history.NumberOfExaminee = numberOfExaminee;
				history.Status = ((numberOfCorrectionDone != numberOfExaminee) ? "Belum Selesai" : "Selesai");
				history.Deadline = deadline;
				model.Histories.Add(history);
			}
			return View(model);
		}

		[AuthorizeUser(Type = "Tutor")]
		public async Task<ActionResult> Detail(int? id)
		{
			int user_id = CurrUser().Id;
			IndexViewModel model = new IndexViewModel();
			if (base.Session["Marking Index View Model"] == null)
			{
				if (!id.HasValue)
				{
					model.Certifications = (from x in examCorrectorRepository.Get((ExamCorrector x) => x.CorrectorId == user_id)
											select x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.Course.Certification).Distinct().ToList();
					model.Periods = new List<Period>();
					model.Courses = new List<Course>();
					model.ExamDates = new List<DateTime>();
					model.StartTimes = new List<string>();
					model.Exams = new List<ExamScoresHistory>();
				}
				else
				{
					ExamSchedule examSchedule = examScheduleRepository.Find(id.Value);
					model.Certifications = (from x in examCorrectorRepository.Get((ExamCorrector x) => x.CorrectorId == user_id)
											select x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.Course.Certification).Distinct().ToList();
					model.Periods = periodRepository.Get((Period x) => x.Id == examSchedule.PeriodId).ToList();
					model.ExamDates = (from x in examScheduleRepository.Get((ExamSchedule x) => (int?)x.Id == id)
									   select x.ExamDate).ToList();
					model.Courses = (from x in examScheduleRepository.Get((ExamSchedule x) => (int?)x.Id == id)
									 select x.Course).ToList();
					model.StartTimes = (from x in examScheduleRepository.Get((ExamSchedule x) => (int?)x.Id == id)
										select x.StartTime.ToTime()).ToList();
					int USERID = CurrUser().Id;
					new List<string>();
					new List<int>();
					_ = DateTime.MinValue;
					List<ExamCorrector> examCorrectors = (from x in examCorrectorRepository.Get((ExamCorrector x) => x.CorrectorId == USERID && x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.Course.CertificationId == examSchedule.Course.CertificationId && x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.CourseId == examSchedule.CourseId && x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.PeriodId == examSchedule.PeriodId && x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.ExamDate == examSchedule.ExamDate)
														  where x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.StartTime == examSchedule.StartTime
														  select x).ToList();
					List<int> listOfRegDetailIds = examCorrectors.Select((ExamCorrector x) => x.ExamScheduleRegistrationDetailId).ToList();
					List<string> listOfMemberIds = examCorrectors.Select((ExamCorrector x) => x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId).ToList();
					List<ExamScoresHistory> exams = new List<ExamScoresHistory>();
					for (int i = 0; i < listOfRegDetailIds.Count(); i++)
					{
						string memId2 = listOfMemberIds[i];
						int detailId2 = listOfRegDetailIds[i];
						ExamScheduleRegistrationDetail reg2 = examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.Id == detailId2).FirstOrDefault();
						int multipleChoiceScoreCorrect = 0;
						int multipleChoiceScoreTotal = 0;
						List<ExamCase> multipleChoiceCase = reg2.ExamCases.Where((ExamCase x) => x.Case.CaseMakerDetail.CaseMaking.CaseType.Name == "Pilihan Ganda").ToList();
						foreach (ExamCase c6 in multipleChoiceCase)
						{
							ExamAnswer ans = examAnswerRepository.Get((ExamAnswer x) => x.ExamCaseId == c6.Id && x.MemberId == memId2).FirstOrDefault();
							if (ans != null && ans.AnswerChoiceId == c6.Case.CaseChoiceId)
							{
								multipleChoiceScoreCorrect++;
							}
							multipleChoiceScoreTotal++;
						}
						int essayScores = 0;
						int essayScoresTotal = 0;
						List<ExamCase> essayCase = reg2.ExamCases.Where((ExamCase x) => x.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "isian").ToList();
						foreach (ExamCase c5 in essayCase)
						{
							if (examScoreRepository.Get((ExamScore x) => x.ExamCaseId == c5.Id && x.MemberId == memId2 && x.CorrectorId == USERID).Count() > 0)
							{
								essayScores += examScoreRepository.Get((ExamScore x) => x.ExamCaseId == c5.Id && x.MemberId == memId2 && x.CorrectorId == USERID).FirstOrDefault().Score;
							}
							essayScoresTotal += 100;
						}
						int casesScores2 = 0;
						int casesScoresTotal2 = 0;
						List<ExamCase> casesCase2 = reg2.ExamCases.Where((ExamCase x) => x.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "kasus").ToList();
						foreach (ExamCase c4 in casesCase2)
						{
							if (examScoreRepository.Get((ExamScore x) => x.ExamCaseId == c4.Id && x.MemberId == memId2 && x.CorrectorId == USERID).Count() > 0)
							{
								casesScores2 += examScoreRepository.Get((ExamScore x) => x.ExamCaseId == c4.Id && x.MemberId == memId2 && x.CorrectorId == USERID).FirstOrDefault().Score;
							}
							casesScoresTotal2 += 100;
						}
						ExamScoresHistory h2 = new ExamScoresHistory();
						ExamScoresHistory examScoresHistory = h2;
						examScoresHistory.Member = await memberWebService.GetMember(base.Request, listOfMemberIds[i]);
						h2.RegistrationDetailId = detailId2;
						h2.ExamMemberId = (from x in certificationRepository.GetMembers((CertificationMember x) => x.CertificationId == reg2.ExamScheduleLocation.ExamSchedule.Course.CertificationId && x.MemberId == reg2.ExamScheduleRegistration.MemberId)
										   where reg2.ExamScheduleRegistration.Date >= x.Date && reg2.ExamScheduleRegistration.Date <= x.Date.AddYears(x.Certification.Duration)
										   select x).LastOrDefault().ExamMemberId;
						if (multipleChoiceScoreTotal != 0)
						{
							h2.MultipleChoiceScore = multipleChoiceScoreCorrect * 100 / multipleChoiceScoreTotal;
						}
						if (essayScoresTotal != 0)
						{
							h2.EssayScore = essayScores * 100 / essayScoresTotal;
						}
						if (casesScoresTotal2 != 0)
						{
							h2.CasesScore = casesScores2 * 100 / casesScoresTotal2;
						}
						h2.MultipleChoiceCount = multipleChoiceScoreTotal;
						h2.EssayCount = essayScoresTotal / 100;
						h2.CasesCount = casesScoresTotal2 / 100;
						ExamCorrector examCorrector2 = examCorrectorRepository.Get((ExamCorrector x) => x.ExamScheduleRegistrationDetailId == h2.RegistrationDetailId && x.CorrectorId == user_id).FirstOrDefault();
						h2.Deadline = examCorrector2?.Deadline.Value ?? DateTime.Now.Date.AddDays(-1.0);
						h2.IsCorrected = examScoreRepository.Get((ExamScore x) => x.ExamCase.ExamScheduleRegistrationDetailId == (int?)detailId2).Any();
						exams.Add(h2);
					}
					model.Exams = exams;
					base.TempData["CertificationId"] = examSchedule.Course.Certification.Id;
					base.TempData["PeriodId"] = examSchedule.PeriodId;
					base.TempData["CourseId"] = examSchedule.CourseId;
					base.TempData["ExamDate"] = examSchedule.ExamDate.ToString("dd MMMM yyyy");
					base.TempData["StartTime"] = examSchedule.StartTime.ToTime();
				}
			}
			else
			{
				model = (IndexViewModel)base.Session["Marking Index View Model"];
				new List<string>();
				new List<int>();
				DateTime zero = DateTime.MinValue;
				List<ExamCorrector> examCorrectors2 = (from x in examCorrectorRepository.Get((ExamCorrector x) => x.CorrectorId == user_id && ((model.CertificationId == 0) ? true : (x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.Course.CertificationId == model.CertificationId)) && ((model.CourseId == 0) ? true : (x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.CourseId == model.CourseId)) && ((model.PeriodId == 0) ? true : (x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.PeriodId == model.PeriodId)) && ((model.ExamDate == zero) ? true : (x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.ExamDate == model.ExamDate)))
													   where model.StartTime.CompareTo(TimeSpan.Zero) == 0 || x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.StartTime == model.StartTime
													   select x).ToList();
				List<int> listOfRegDetailIds2 = examCorrectors2.Select((ExamCorrector x) => x.ExamScheduleRegistrationDetailId).ToList();
				List<string> listOfMemberIds2 = examCorrectors2.Select((ExamCorrector x) => x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId).ToList();
				List<ExamScoresHistory> exams2 = new List<ExamScoresHistory>();
				for (int j = 0; j < listOfRegDetailIds2.Count(); j++)
				{
					string memId = listOfMemberIds2[j];
					int detailId = listOfRegDetailIds2[j];
					ExamScheduleRegistrationDetail reg = examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.Id == detailId).FirstOrDefault();
					int multipleChoiceScoreCorrect2 = 0;
					int multipleChoiceScoreTotal2 = 0;
					List<ExamCase> multipleChoiceCase2 = reg.ExamCases.Where((ExamCase x) => x.Case.CaseMakerDetail.CaseMaking.CaseType.Name == "Pilihan Ganda").ToList();
					foreach (ExamCase c3 in multipleChoiceCase2)
					{
						ExamAnswer ans2 = examAnswerRepository.Get((ExamAnswer x) => x.ExamCaseId == c3.Id && x.MemberId == memId).FirstOrDefault();
						if (ans2 != null && ans2.AnswerChoiceId == c3.Case.CaseChoiceId)
						{
							multipleChoiceScoreCorrect2++;
						}
						multipleChoiceScoreTotal2++;
					}
					int essayScores2 = 0;
					int essayScoresTotal2 = 0;
					List<ExamCase> essayCase2 = reg.ExamCases.Where((ExamCase x) => x.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "isian").ToList();
					foreach (ExamCase c2 in essayCase2)
					{
						if (examScoreRepository.Get((ExamScore x) => x.ExamCaseId == c2.Id && x.MemberId == memId && x.CorrectorId == user_id).Count() > 0)
						{
							essayScores2 += examScoreRepository.Get((ExamScore x) => x.ExamCaseId == c2.Id && x.MemberId == memId && x.CorrectorId == user_id).FirstOrDefault().Score;
						}
						essayScoresTotal2 += 100;
					}
					int casesScores = 0;
					int casesScoresTotal = 0;
					List<ExamCase> casesCase = reg.ExamCases.Where((ExamCase x) => x.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "kasus").ToList();
					foreach (ExamCase c in casesCase)
					{
						if (examScoreRepository.Get((ExamScore x) => x.ExamCaseId == c.Id && x.MemberId == memId && x.CorrectorId == user_id).Count() > 0)
						{
							casesScores += examScoreRepository.Get((ExamScore x) => x.ExamCaseId == c.Id && x.MemberId == memId && x.CorrectorId == user_id).FirstOrDefault().Score;
						}
						casesScoresTotal += 100;
					}
					ExamScoresHistory h = new ExamScoresHistory();
					ExamScoresHistory examScoresHistory = h;
					examScoresHistory.Member = await memberWebService.GetMember(base.Request, listOfMemberIds2[j]);
					h.RegistrationDetailId = detailId;
					h.ExamMemberId = (from x in certificationRepository.GetMembers((CertificationMember x) => x.CertificationId == reg.ExamScheduleLocation.ExamSchedule.Course.CertificationId && x.MemberId == reg.ExamScheduleRegistration.MemberId)
									  where reg.ExamScheduleRegistration.Date >= x.Date && reg.ExamScheduleRegistration.Date <= x.Date.AddYears(x.Certification.Duration)
									  select x).LastOrDefault().ExamMemberId;
					if (multipleChoiceScoreTotal2 != 0)
					{
						h.MultipleChoiceScore = multipleChoiceScoreCorrect2 * 100 / multipleChoiceScoreTotal2;
					}
					if (essayScoresTotal2 != 0)
					{
						h.EssayScore = essayScores2 * 100 / essayScoresTotal2;
					}
					if (casesScoresTotal != 0)
					{
						h.CasesScore = casesScores * 100 / casesScoresTotal;
					}
					h.MultipleChoiceCount = multipleChoiceScoreTotal2;
					h.EssayCount = essayScoresTotal2 / 100;
					h.CasesCount = casesScoresTotal / 100;
					ExamCorrector examCorrector = examCorrectorRepository.Get((ExamCorrector x) => x.ExamScheduleRegistrationDetailId == h.RegistrationDetailId && x.CorrectorId == user_id).FirstOrDefault();
					h.Deadline = examCorrector?.Deadline.Value ?? DateTime.Now.Date.AddDays(-1.0);
					h.IsCorrected = examScoreRepository.Get((ExamScore x) => x.ExamCase.ExamScheduleRegistrationDetailId == (int?)detailId).Any();
					exams2.Add(h);
				}
				model.Exams = exams2;
				base.TempData["CertificationId"] = model.CertificationId;
				base.TempData["PeriodId"] = model.PeriodId;
				base.TempData["CourseId"] = model.CourseId;
				base.TempData["ExamDate"] = model.ExamDate.ToString("dd MMMM yyyy");
				base.TempData["StartTime"] = model.StartTime.ToTime();
			}
			return View(model);
		}

		[AuthorizeUser(Type = "Tutor")]
		public ActionResult GetCourseByMarking(SearchMarkingViewModel data)
		{
			int user_id = CurrUser().Id;
			var courses = (from x in examCorrectorRepository.Get((ExamCorrector x) => x.CorrectorId == user_id && ((data.Certification == 0) ? true : (x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.Course.CertificationId == data.Certification)))
						   select new
						   {
							   x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.Course.Id,
							   x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.Course.Name
						   }).Distinct().ToList();
			return ResponseJson("select", JsonSerialize(courses));
		}

		[AuthorizeUser(Type = "Tutor")]
		public ActionResult GetPeriodByMarking(SearchMarkingViewModel data)
		{
			int user_id = CurrUser().Id;
			var periods = (from x in examCorrectorRepository.Get((ExamCorrector x) => x.CorrectorId == user_id && ((data.Certification == 0) ? true : (x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.Course.CertificationId == data.Certification)) && ((data.Course == 0) ? true : (x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.CourseId == data.Course)))
						   select new
						   {
							   x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.Period.Id,
							   x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.Period.Name
						   }).Distinct().ToList();
			return ResponseJson("select", JsonSerialize(periods));
		}

		[AuthorizeUser(Type = "Tutor")]
		public ActionResult GetExamDateByMarking(SearchMarkingViewModel data)
		{
			int user_id = CurrUser().Id;
			var examDates = (from x in examCorrectorRepository.Get((ExamCorrector x) => x.CorrectorId == user_id && ((data.Certification == 0) ? true : (x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.Course.CertificationId == data.Certification)) && ((data.Course == 0) ? true : (x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.CourseId == data.Course)) && ((data.Period == 0) ? true : (x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.PeriodId == data.Period)))
							 select new
							 {
								 Id = x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.ExamDate.ToString("dd MMMM yyyy"),
								 Name = x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.ExamDate.ToString("dd MMMM yyyy")
							 }).Distinct().ToList();
			return ResponseJson("select", JsonSerialize(examDates));
		}

		[AuthorizeUser(Type = "Tutor")]
		public ActionResult GetExamTimeByMarking(SearchMarkingViewModel data)
		{
			int user_id = CurrUser().Id;
			var examTimes = (from x in examCorrectorRepository.Get((ExamCorrector x) => x.CorrectorId == user_id && ((data.Certification == 0) ? true : (x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.Course.CertificationId == data.Certification)) && ((data.Course == 0) ? true : (x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.CourseId == data.Course)) && ((data.Period == 0) ? true : (x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.PeriodId == data.Period)))
							 where data.ExamDate == "0" || x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.ExamDate.ToString("dd MMMM yyyy") == data.ExamDate
							 select new
							 {
								 Id = x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.StartTime.ToTime(),
								 Name = x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.StartTime.ToTime() + " - " + x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.EndTime.ToTime()
							 }).Distinct().ToList();
			return ResponseJson("select", JsonSerialize(examTimes));
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Tutor")]
		public async Task<ActionResult> Detail(IndexViewModel data)
		{
			int USERID = CurrUser().Id;
			IndexViewModel model = new IndexViewModel
			{
				Certifications = (from x in examCorrectorRepository.Get((ExamCorrector x) => x.CorrectorId == USERID)
								  select x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.Course.Certification).Distinct().ToList(),
				Periods = new List<Period>(),
				Courses = new List<Course>(),
				ExamDates = new List<DateTime>(),
				StartTimes = new List<string>(),
				Exams = new List<ExamScoresHistory>()
			};
			new List<string>();
			new List<int>();
			DateTime zero = DateTime.MinValue;
			List<ExamCorrector> examCorrectors = (from x in examCorrectorRepository.Get((ExamCorrector x) => x.CorrectorId == USERID && ((data.CertificationId == 0) ? true : (x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.Course.CertificationId == data.CertificationId)) && ((data.CourseId == 0) ? true : (x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.CourseId == data.CourseId)) && ((data.PeriodId == 0) ? true : (x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.PeriodId == data.PeriodId)) && ((data.ExamDate == zero) ? true : (x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.ExamDate == data.ExamDate)))
												  where data.StartTime.CompareTo(TimeSpan.Zero) == 0 || x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.StartTime == data.StartTime
												  select x).ToList();
			List<int> listOfRegDetailIds = examCorrectors.Select((ExamCorrector x) => x.ExamScheduleRegistrationDetailId).ToList();
			List<string> listOfMemberIds = examCorrectors.Select((ExamCorrector x) => x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId).ToList();
			List<ExamScoresHistory> exams = new List<ExamScoresHistory>();
			for (int i = 0; i < listOfRegDetailIds.Count(); i++)
			{
				string memId = listOfMemberIds[i];
				int id = listOfRegDetailIds[i];
				ExamScheduleRegistrationDetail reg = examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.Id == id).FirstOrDefault();
				int multipleChoiceScoreCorrect = 0;
				int multipleChoiceScoreTotal = 0;
				List<ExamCase> multipleChoiceCase = reg.ExamCases.Where((ExamCase x) => x.Case.CaseMakerDetail.CaseMaking.CaseType.Name == "Pilihan Ganda").ToList();
				foreach (ExamCase c3 in multipleChoiceCase)
				{
					ExamAnswer ans = examAnswerRepository.Get((ExamAnswer x) => x.ExamCaseId == c3.Id && x.MemberId == memId).FirstOrDefault();
					if (ans != null && ans.AnswerChoiceId == c3.Case.CaseChoiceId)
					{
						multipleChoiceScoreCorrect++;
					}
					multipleChoiceScoreTotal++;
				}
				int essayScores = 0;
				int essayScoresTotal = 0;
				List<ExamCase> essayCase = reg.ExamCases.Where((ExamCase x) => x.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "isian").ToList();
				foreach (ExamCase c2 in essayCase)
				{
					if (examScoreRepository.Get((ExamScore x) => x.ExamCaseId == c2.Id && x.MemberId == memId && x.CorrectorId == USERID).Count() > 0)
					{
						essayScores += examScoreRepository.Get((ExamScore x) => x.ExamCaseId == c2.Id && x.MemberId == memId && x.CorrectorId == USERID).FirstOrDefault().Score;
					}
					essayScoresTotal += 100;
				}
				int casesScores = 0;
				int casesScoresTotal = 0;
				List<ExamCase> casesCase = reg.ExamCases.Where((ExamCase x) => x.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "kasus").ToList();
				foreach (ExamCase c in casesCase)
				{
					if (examScoreRepository.Get((ExamScore x) => x.ExamCaseId == c.Id && x.MemberId == memId && x.CorrectorId == USERID).Count() > 0)
					{
						casesScores += examScoreRepository.Get((ExamScore x) => x.ExamCaseId == c.Id && x.MemberId == memId && x.CorrectorId == USERID).FirstOrDefault().Score;
					}
					casesScoresTotal += 100;
				}
				ExamScoresHistory h = new ExamScoresHistory();
				ExamScoresHistory examScoresHistory = h;
				examScoresHistory.Member = await memberWebService.GetMember(base.Request, listOfMemberIds[i]);
				h.RegistrationDetailId = id;
				h.ExamMemberId = (from x in certificationRepository.GetMembers((CertificationMember x) => x.CertificationId == reg.ExamScheduleLocation.ExamSchedule.Course.CertificationId && x.MemberId == reg.ExamScheduleRegistration.MemberId)
								  where reg.ExamScheduleRegistration.Date >= x.Date && reg.ExamScheduleRegistration.Date <= x.Date.AddYears(x.Certification.Duration)
								  select x).LastOrDefault().ExamMemberId;
				if (multipleChoiceScoreTotal != 0)
				{
					h.MultipleChoiceScore = multipleChoiceScoreCorrect * 100 / multipleChoiceScoreTotal;
				}
				if (essayScoresTotal != 0)
				{
					h.EssayScore = essayScores * 100 / essayScoresTotal;
				}
				if (casesScoresTotal != 0)
				{
					h.CasesScore = casesScores * 100 / casesScoresTotal;
				}
				h.MultipleChoiceCount = multipleChoiceScoreTotal;
				h.EssayCount = essayScoresTotal / 100;
				h.CasesCount = casesScoresTotal / 100;
				ExamCorrector examCorrector = examCorrectorRepository.Get((ExamCorrector x) => x.ExamScheduleRegistrationDetailId == h.RegistrationDetailId && x.CorrectorId == USERID).FirstOrDefault();
				h.Deadline = examCorrector?.Deadline.Value ?? DateTime.Now.Date.AddDays(-1.0);
				h.IsCorrected = examScoreRepository.Get((ExamScore x) => x.ExamCase.ExamScheduleRegistrationDetailId == (int?)id).Any();
				exams.Add(h);
			}
			model.Exams = exams;
			base.TempData["CertificationId"] = data.CertificationId;
			base.TempData["PeriodId"] = data.PeriodId;
			base.TempData["CourseId"] = data.CourseId;
			base.TempData["ExamDate"] = data.ExamDate.ToString("dd MMMM yyyy");
			base.TempData["StartTime"] = data.StartTime.ToTime();
			model.CertificationId = data.CertificationId;
			model.PeriodId = data.PeriodId;
			model.CourseId = data.CourseId;
			model.ExamDate = data.ExamDate;
			model.StartTime = data.StartTime;
			base.Session["Marking Index View Model"] = model;
			return View(model);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Tutor")]
		public async Task<ActionResult> GetScoreDetail()
		{
			int USERID = CurrUser().Id;
			int.TryParse(base.Request.QueryString["id"], out var examScheduleId);
			if (examScheduleId == 0)
			{
				return Json(new
				{
					status = "error",
					message = "Invalid ID"
				});
			}
			ExamSchedule sch = examScheduleRepository.Get((ExamSchedule x) => x.Id == examScheduleId).FirstOrDefault();
			if (sch == null)
			{
				return Json(new
				{
					status = "error",
					message = "Schedule not Found"
				});
			}
			List<string> listOfMemberIds = new List<string>();
			List<int> listOfRegDetailIds = new List<int>();
			foreach (ExamScheduleLocation loc in sch.ExamScheduleLocations)
			{
				foreach (ExamScheduleRegistrationDetail reg2 in loc.ExamScheduleRegistrationDetails)
				{
					if (reg2.ExamScheduleVerifications.Where((ExamScheduleVerification x) => x.Approved == 1).FirstOrDefault() != null && !listOfRegDetailIds.Contains(reg2.Id) && examCorrectorRepository.Get((ExamCorrector x) => x.CorrectorId == USERID && x.ExamScheduleRegistrationDetailId == reg2.Id).Count() > 0)
					{
						listOfMemberIds.Add(reg2.ExamScheduleRegistration.MemberId);
						listOfRegDetailIds.Add(reg2.Id);
					}
				}
			}
			List<ExamScoresHistory> histories = new List<ExamScoresHistory>();
			for (int i = 0; i < listOfMemberIds.Count(); i++)
			{
				string memId = listOfMemberIds[i];
				int id = listOfRegDetailIds[i];
				ExamScheduleRegistrationDetail reg = examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.Id == id).FirstOrDefault();
				int multipleChoiceScoreCorrect = 0;
				int multipleChoiceScoreTotal = 0;
				List<ExamCase> multipleChoiceCase = reg.ExamCases.Where((ExamCase x) => x.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "pilihan ganda").ToList();
				foreach (ExamCase c3 in multipleChoiceCase)
				{
					ExamAnswer ans = examAnswerRepository.Get((ExamAnswer x) => x.ExamCaseId == c3.Id && x.MemberId == memId).FirstOrDefault();
					if (ans != null && ans.AnswerChoiceId == c3.Case.CaseChoiceId)
					{
						multipleChoiceScoreCorrect++;
					}
					multipleChoiceScoreTotal++;
				}
				int essayScores = 0;
				int essayScoresTotal = 0;
				List<ExamCase> essayCase = reg.ExamCases.Where((ExamCase x) => x.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "isian").ToList();
				foreach (ExamCase c2 in essayCase)
				{
					if (examScoreRepository.Get((ExamScore x) => x.ExamCaseId == c2.Id && x.MemberId == memId && x.CorrectorId == USERID).Count() > 0)
					{
						essayScores += examScoreRepository.Get((ExamScore x) => x.ExamCaseId == c2.Id && x.MemberId == memId && x.CorrectorId == USERID).FirstOrDefault().Score;
					}
					essayScoresTotal += 100;
				}
				int casesScores = 0;
				int casesScoresTotal = 0;
				List<ExamCase> casesCase = reg.ExamCases.Where((ExamCase x) => x.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "kasus").ToList();
				foreach (ExamCase c in casesCase)
				{
					if (examScoreRepository.Get((ExamScore x) => x.ExamCaseId == c.Id && x.MemberId == memId && x.CorrectorId == USERID).Count() > 0)
					{
						casesScores += examScoreRepository.Get((ExamScore x) => x.ExamCaseId == c.Id && x.MemberId == memId && x.CorrectorId == USERID).FirstOrDefault().Score;
					}
					casesScoresTotal += 100;
				}
				ExamScoresHistory h = new ExamScoresHistory();
				ExamScoresHistory examScoresHistory = h;
				examScoresHistory.Member = await memberWebService.GetMember(base.Request, listOfMemberIds[i]);
				h.RegistrationDetailId = id;
				h.ExamMemberId = (from x in certificationRepository.GetMembers((CertificationMember x) => x.CertificationId == reg.ExamScheduleLocation.ExamSchedule.Course.CertificationId && x.MemberId == reg.ExamScheduleRegistration.MemberId)
								  where reg.ExamScheduleRegistration.Date >= x.Date && reg.ExamScheduleRegistration.Date <= x.Date.AddYears(x.Certification.Duration)
								  select x).LastOrDefault().ExamMemberId;
				if (multipleChoiceScoreTotal != 0)
				{
					h.MultipleChoiceScore = multipleChoiceScoreCorrect * 100 / multipleChoiceScoreTotal;
				}
				if (essayScoresTotal != 0)
				{
					h.EssayScore = essayScores * 100 / essayScoresTotal;
				}
				if (casesScoresTotal != 0)
				{
					h.CasesScore = casesScores * 100 / casesScoresTotal;
				}
				h.MultipleChoiceCount = multipleChoiceScoreTotal;
				h.EssayCount = essayScoresTotal / 100;
				h.CasesCount = casesScoresTotal / 100;
				histories.Add(h);
			}
			return Json(histories);
		}

		[AuthorizeUser(Type = "Tutor")]
		public ActionResult Reference()
		{
			int.TryParse(base.Request.QueryString["id"], out var examCaseId);
			if (examCaseId == 0)
			{
				return Json(new
				{
					status = "error"
				}, JsonRequestBehavior.AllowGet);
			}
			ExamCase examCase = examCaseRepository.Find(examCaseId);
			if (examCase == null)
			{
				return Json(new
				{
					status = "error"
				}, JsonRequestBehavior.AllowGet);
			}
			ReferenceViewModel model = new ReferenceViewModel();
			model.Case = HttpUtility.HtmlDecode(examCase.Case.Question);
			model.Answer = HttpUtility.HtmlDecode(examCase.Case.Answer);
			model.AnswerImage = examCase.Case.AnswerImage;
			model.Image = examCase.Case.Image;
			model.Reference = examCase.Case.Reference;
			model.Syllabus = examCase.Case.SyllabusSubMaterial.Syllabu.Name;
			model.SubSyllabus = examCase.Case.SyllabusSubMaterial.Name;
			model.Course = examCase.Case.SyllabusSubMaterial.Syllabu.Course.Name;
			model.UnderstandingLevel = examCase.Case.SyllabusSubMaterial.Syllabu.UnderstandingLevel.Name;
			model.CaseDifficulty = examCase.Case.CaseDifficulty.Name;
			return Json(new
			{
				status = "success",
				data = model
			}, JsonRequestBehavior.AllowGet);
		}

		[AuthorizeUser(Type = "Admin")]
		public async Task<ActionResult> TrackingDetail(int id)
		{
			DetailViewModel data = new DetailViewModel
			{
				ExamCorrectors = examCorrectorRepository.Get((ExamCorrector x) => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == id).ToList(),
				Correctors = examScheduleRepository.Find(id).Users.ToList(),
				Request = base.Request
			};
			data.Members = new List<Member>();
			foreach (ExamCorrector item in data.ExamCorrectors.ToList())
			{
				List<Member> members = data.Members;
				members.Add(await data.GetMemberIn(item.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId));
			}
			return View(data);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult TrackingDetail(DetailPostViewModel temp)
		{
			if (temp.Ids == null || temp.Ids.Where((KeyValuePair<string, bool> x) => x.Value).Count() <= 0)
			{
				ExamCorrector examCorrector = examCorrectorRepository.Get((ExamCorrector x) => x.CorrectorId == temp.CorrectorId && x.ExamScheduleRegistrationDetailId == temp.ExamScheduleRegistrationDetailId).FirstOrDefault();
				examCorrector.Deadline = temp.Deadline;
			}
			else
			{
				foreach (KeyValuePair<string, bool> item in temp.Ids.Where((KeyValuePair<string, bool> x) => x.Value).ToList())
				{
					string[] id = item.Key.Split('#');
					int RegistrationDetailId = int.Parse(id[0]);
					int CorrectorId = int.Parse(id[1]);
					User u = userRepository.Find(temp.CorrectorId);
					if (IsExists(temp.CorrectorId, RegistrationDetailId, CorrectorId))
					{
						return ResponseJson("error", "Korektor " + u.Username + " sudah mengoreksi peserta yang sama");
					}
					ExamCorrector examCorrector2 = examCorrectorRepository.Get((ExamCorrector x) => x.CorrectorId == CorrectorId && x.ExamScheduleRegistrationDetailId == RegistrationDetailId).FirstOrDefault();
					examCorrector2.CorrectorId = temp.CorrectorId;
					examCorrector2.Deadline = temp.Deadline;
				}
			}
			examCorrectorRepository.SaveChanges();
			return ResponseJson("success", "Korektor dan deadline berhasil diubah");
		}

		[AuthorizeUser(Type = "Admin")]
		public bool IsExists(int CorrectorId, int RegistrationDetailId, int old)
		{
			return examCorrectorRepository.Get((ExamCorrector x) => x.CorrectorId != old && x.CorrectorId == CorrectorId && x.ExamScheduleRegistrationDetailId == RegistrationDetailId).Count() > 0;
		}

		[AuthorizeUser(Type = "Admin")]
		public ActionResult Tracking()
		{
			TrackingViewModel data = new TrackingViewModel
			{
				Certifications = certificationRepository.Get(),
				Statuses = new Dictionary<int, string>
			{
				{
					1,
					Enums.TrackingStatus.Selesai.ToString()
				},
				{
					2,
					Enums.TrackingStatus.Belum_Selesai.ToString().Replace("_", " ")
				}
			}
			};
			if (base.Session[Key.EXAM_RESULT_TRACKING] != null)
			{
				object savedSchedules = base.Session[Key.EXAM_RESULT_TRACKING];
				List<int> scheduleIds = savedSchedules as List<int>;
				data.ExamSchedules = scheduleIds != null
					? examScheduleRepository.Get(scheduleIds)
					: savedSchedules as List<ExamSchedule>;
				if (base.Session[Key.EXAM_RESULT_SEARCH] != null)
				{
					TrackingPostViewModel t = (TrackingPostViewModel)base.Session[Key.EXAM_RESULT_SEARCH];
					base.TempData["Certification"] = t.CertificationId;
					base.TempData["Course"] = t.CourseId;
					base.TempData["Status"] = t.StatusId;
					base.TempData["StartDate"] = (t.StartDate.HasValue ? t.StartDate.Value.ToString("dd MMMM yyyy") : "");
					base.TempData["EndDate"] = (t.EndDate.HasValue ? t.EndDate.Value.ToString("dd MMMM yyyy") : "");
				}
			}
			return View(data);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult Tracking(TrackingPostViewModel temp)
		{
			base.Session[Key.EXAM_RESULT_TRACKING] = examScheduleRepository.Get((ExamSchedule x) => ((temp.CertificationId == 0) ? true : (temp.CertificationId == x.Course.CertificationId)) && ((temp.CourseId == 0) ? true : (temp.CourseId == x.CourseId)) && ((temp.StartDate == null) ? true : (x.ExamDate >= temp.StartDate)) && ((temp.EndDate == null) ? true : (x.ExamDate <= temp.EndDate)))
				.Select(x => x.Id).ToList();
			base.Session[Key.EXAM_RESULT_SEARCH] = temp;
			return RedirectToAction("Tracking");
		}

		[AuthorizeUser(Type = "Admin")]
		public ActionResult Generate()
		{
			List<Certification> certifications = certificationRepository.Get();
			GenerateViewModel model = new GenerateViewModel();
			if (base.Session[Key.CORRECTOR_SEARCH] == null)
			{
				model.Certifications = certifications;
				model.Periods = new List<Period>();
				model.Courses = new List<Course>();
				model.ExamDates = new List<DateTime>();
				model.ExamSchedules = new List<ExamSchedule>();
				model.NumberOfExaminee = new List<int>();
				model.CorrectorDeadline = new List<DateTime>();
			}
			else
			{
				model = (GenerateViewModel)base.Session[Key.CORRECTOR_SEARCH];
				GenerateViewModel data = (GenerateViewModel)base.Session[Key.CORRECTOR_SEARCH_DATA];
				base.TempData["CertificationId"] = data.CertificationId;
				base.TempData["PeriodId"] = data.PeriodId;
				base.TempData["CourseId"] = data.CourseId;
				base.TempData["ExamDate"] = data.ExamDate;
				base.Session[Key.CORRECTOR_SEARCH] = null;
				base.Session[Key.CORRECTOR_SEARCH_DATA] = null;
			}
			return View(model);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult Generate(GenerateViewModel data)
		{
			GenerateViewModel model = new GenerateViewModel();
			model.Certifications = certificationRepository.GetActive();
			model.Periods = periodRepository.Get((Period x) => x.CertificationId == data.CertificationId).ToList();
			model.Courses = courseRepository.Get((Course x) => x.CertificationId == data.CertificationId).ToList();
			model.ExamDates = new List<DateTime>();
			model.ExamSchedules = new List<ExamSchedule>();
			model.NumberOfExaminee = new List<int>();
			model.CorrectorDeadline = new List<DateTime>();
			List<ExamSchedule> examSchedules = (from x in examScheduleRepository.Get()
												where x.ExamDate.AddMinutes(x.StartTime.TotalMinutes) <= DateTime.Now
												select x).ToList();
			foreach (ExamSchedule examSchedule in examSchedules)
			{
				if (model.Periods.Where((Period x) => x.Id == examSchedule.PeriodId).Count() != 0 && model.Courses.Where((Course x) => x.Id == examSchedule.CourseId).Count() != 0 && !model.ExamDates.Contains(examSchedule.ExamDate))
				{
					model.ExamDates.Add(examSchedule.ExamDate);
				}
			}
			foreach (ExamSchedule examSchedule2 in examSchedules)
			{
				if ((data.PeriodId != 0 && examSchedule2.PeriodId != data.PeriodId) || (data.CourseId != 0 && examSchedule2.CourseId != data.CourseId) || (!(data.ExamDate == DateTime.MinValue) && !(examSchedule2.ExamDate == data.ExamDate)))
				{
					continue;
				}
				model.ExamSchedules.Add(examSchedule2);
				int numberOfExaminee = 0;
				bool deadlineSet = false;
				foreach (ExamScheduleLocation loc in examSchedule2.ExamScheduleLocations)
				{
					foreach (ExamScheduleRegistrationDetail det in loc.ExamScheduleRegistrationDetails)
					{
						if (det.ExamScheduleVerifications.Where((ExamScheduleVerification x) => x.Approved == 1).FirstOrDefault() == null)
						{
							continue;
						}
						numberOfExaminee++;
						if (!deadlineSet)
						{
							ExamCorrector corrector = det.ExamCorrectors.Where(delegate (ExamCorrector x)
							{
								_ = x.Deadline.Value;
								return x.Deadline.Value != DateTime.MinValue;
							}).FirstOrDefault();
							if (corrector != null)
							{
								model.CorrectorDeadline.Add(corrector.Deadline.Value);
								deadlineSet = true;
							}
						}
					}
				}
				if (!deadlineSet)
				{
					model.CorrectorDeadline.Add(DateTime.MinValue);
				}
				model.NumberOfExaminee.Add(numberOfExaminee);
			}
			base.Session[Key.CORRECTOR_SEARCH] = model;
			base.Session[Key.CORRECTOR_SEARCH_DATA] = data;
			return ResponseJson("redirect", base.Url.Action("Generate"));
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult SubmitReset(GenerateViewModel data)
		{
			if (data.ExamSchedules == null)
			{
				data.ExamSchedules = (from x in examScheduleRepository.Get((ExamSchedule x) => x.Course.CertificationId == data.CertificationId && x.CourseId == data.CourseId && x.PeriodId == data.PeriodId && x.ExamDate == data.ExamDate)
									  where (from y in x.ExamScheduleLocations.SelectMany((ExamScheduleLocation y) => y.ExamScheduleRegistrationDetails).SelectMany((ExamScheduleRegistrationDetail y) => y.ExamCases)
											 where y.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() != "pilihan ganda"
											 select y).Distinct().Count() > 0
									  select x).ToList();
			}
			if (data.ExamSchedules != null)
			{
				foreach (ExamSchedule schedule in data.ExamSchedules)
				{
					List<ExamScheduleRegistrationDetail> details = (from x in schedule.ExamScheduleLocations.SelectMany((ExamScheduleLocation x) => x.ExamScheduleRegistrationDetails)
																	where x.ExamScheduleVerifications.Where((ExamScheduleVerification y) => y.Approved == 1).Count() > 0
																	select x).Distinct().ToList();
					foreach (ExamScheduleRegistrationDetail detail in details)
					{
						List<ExamCorrector> examCorrectors = examCorrectorRepository.Get((ExamCorrector x) => x.ExamScheduleRegistrationDetailId == detail.Id).ToList();
						foreach (ExamCorrector examCorrector in examCorrectors)
						{
							examCorrectorRepository.Delete(examCorrector);
						}
					}
				}
			}
			return ResponseJson("success", "Korektor sudah berhasil direset");
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult SubmitGenerate(GenerateViewModel data)
		{
			List<ExamCorrector> allCorrectors = new List<ExamCorrector>();
			if (data.ExamSchedules == null)
			{
				data.ExamSchedules = (from x in examScheduleRepository.Get((ExamSchedule x) => x.Course.CertificationId == data.CertificationId && x.CourseId == data.CourseId && x.PeriodId == data.PeriodId && x.ExamDate == data.ExamDate)
									  where (from y in x.ExamScheduleLocations.SelectMany((ExamScheduleLocation y) => y.ExamScheduleRegistrationDetails).SelectMany((ExamScheduleRegistrationDetail y) => y.ExamCases)
											 where y.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() != "pilihan ganda"
											 select y).Distinct().Count() > 0
									  select x).ToList();
			}
			if (data.ExamSchedules != null)
			{
				for (int k = 0; k < data.ExamSchedules.Count(); k++)
				{
					int schId = data.ExamSchedules[k].Id;
					ExamSchedule schedule = examScheduleRepository.Find(schId);
					List<User> correctorList = schedule.Users.ToList();
					ExamCorrector examCorrector = examCorrectorRepository.Get((ExamCorrector x) => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == schId).LastOrDefault();
					int numberOfCorrectorsPerExaminee = (from x in schedule.Course.CourseHistories
														 where (x.ValidTo.HasValue && examCorrector != null && examCorrector.GeneratedAt < x.ValidTo) || !x.ValidTo.HasValue
														 orderby x.Id
														 select x).FirstOrDefault().CorrectorCount.Value;
					if (correctorList.Count < numberOfCorrectorsPerExaminee)
					{
						return ResponseJson("error", "Jumlah korektor tidak mencukupi jumlah korektor per peserta");
					}
					List<ExamScheduleRegistrationDetail> details = (from x in schedule.ExamScheduleLocations.SelectMany((ExamScheduleLocation x) => x.ExamScheduleRegistrationDetails)
																	where x.ExamScheduleVerifications.Where((ExamScheduleVerification y) => y.Approved == 1).Count() > 0
																	select x).Distinct().ToList();
					for (int i = 0; i < details.Count(); i++)
					{
						int temp = details[i].Id;
						int count = examCorrectorRepository.Get((ExamCorrector x) => x.ExamScheduleRegistrationDetailId == temp).Count();
						foreach (ExamCorrector item in examCorrectorRepository.Get((ExamCorrector x) => x.ExamScheduleRegistrationDetailId == temp))
						{
							item.Deadline = data.Deadline;
							examCorrectorRepository.Update(item);
						}
						List<ExamCorrector> correctors = new List<ExamCorrector>();
						for (int j = count; j < numberOfCorrectorsPerExaminee; j++)
						{
							User randomCorrector = null;
							ExamCorrector newCorrector = null;
							newCorrector = new ExamCorrector();
							newCorrector.ExamScheduleRegistrationDetailId = details[i].Id;
							randomCorrector = null;
							while (randomCorrector == null || correctors.Where((ExamCorrector x) => randomCorrector != null && x.CorrectorId == randomCorrector.Id).Count() != 0)
							{
								randomCorrector = correctorList[new Random().Next(0, correctorList.Count)];
							}
							newCorrector.CorrectorId = randomCorrector.Id;
							newCorrector.Deadline = data.Deadline;
							newCorrector.GeneratedAt = DateTime.Now;
							correctors.Add(newCorrector);
							allCorrectors.Add(newCorrector);
						}
						examCorrectorRepository.Add(correctors);
					}
					Email e = emailRepository.Find(1011).Clone();
					string content_ori = e.Content;
					string content = e.Content;
					foreach (int item2 in allCorrectors.Select((ExamCorrector x) => x.CorrectorId).Distinct().ToList())
					{
						content = content_ori;
						User u = userRepository.Find(item2);
						content = content.Replace("{SUBJEKUJIAN}", schedule.Course.Name.ToLower());
						content = content.Replace("{SERTIFIKASI}", schedule.Course.Certification.Name.ToLower());
						content = content.Replace("{TANGGALUJIAN}", schedule.ExamDate.ToString("dd MMMM yyyy"));
						content = content.Replace("{WAKTUMULAI}", schedule.StartTime.ToTime());
						content = content.Replace("{WAKTUSELESAI}", schedule.EndTime.ToTime());
						content = content.Replace("{JUMLAHPESERTA}", allCorrectors.Where((ExamCorrector x) => x.CorrectorId == u.Id).Count().ToString());
						content = content.Replace("{DEADLINE}", data.Deadline.ToString("dd MMMM yyyy"));
						Notification l = new Notification
						{
							From = CurrAdmin().Id.ToString(),
							To = u.Id.ToString(),
							Subject = "Jadwal Koreksi Ujian",
							SendOn = DateTime.Now,
							Content = content
						};
						notificationRepository.Add(l);
						e.Content = content;
						SendEmail(u.Email, e);
						SendEmail(u.EmailIAI, e);
					}
				}
				return ResponseJson("successAndRedirect", "Deadline berhasil diatur", base.Url.Action("Generate"));
			}
			return ResponseJson("error", "Deadline tidak berhasil diatur");
		}

		[AuthorizeUser(Type = "Admin")]
		public void SendEmail(string to, Email e)
		{
			if (to != null && to != "")
			{
				e.Send(to);
			}
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Tutor")]
		public ActionResult GetCourses(int id)
		{
			List<Course> courses = (from x in examScheduleRepository.Get()
									where id == 0 || x.Course.CertificationId == id
									select x.Course).Distinct().ToList();
			courses = courses.Select((Course x) => new Course
			{
				Id = x.Id,
				Name = x.Name
			}).ToList();
			return ResponseJson("select", JsonSerialize(courses));
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Tutor")]
		public ActionResult GetPeriods(int id, int courseId)
		{
			List<Period> periods = (from x in examScheduleRepository.Get()
									where id == 0 || (x.Course.CertificationId == id && courseId == 0) || x.CourseId == courseId
									select x.Period).Distinct().ToList();
			periods = periods.Select((Period x) => new Period
			{
				Id = x.Id,
				Name = x.Name
			}).ToList();
			return ResponseJson("select", JsonSerialize(periods));
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Tutor")]
		public ActionResult GetExamDates(int id, int periodId, int courseId)
		{
			List<DateTime> dates = (from x in examScheduleRepository.Get()
									where id == 0 || (x.Course.CertificationId == id && courseId == 0) || (x.CourseId == courseId && periodId == 0) || x.PeriodId == periodId
									select x.ExamDate).Distinct().ToList();
			var datess = dates.Select((DateTime x) => new
			{
				Id = x.ToString("dd MMMM yyyy"),
				Name = x.ToString("dd MMMM yyyy")
			}).ToList();
			return ResponseJson("select", JsonSerialize(datess));
		}
	}
}
