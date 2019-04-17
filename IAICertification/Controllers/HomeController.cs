using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Extensions;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.Home;
using IAICertification.WebServices;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using static IAICertification.Extensions.Enums;

namespace IAICertification.Controllers
{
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

        [AuthorizeUser(Type = "Member|Tutor|Reviewer")]
        public ActionResult Index()
        {
            if (Session[Key.LOGIN_TYPE].ToString() == Key.TUTOR)
            {
                return RedirectToAction("Tutor");
            }
            else if (Session[Key.LOGIN_TYPE].ToString() == Key.REVIEWER)
            {
                return RedirectToAction("Reviewer");
            }
            else
            {
                return RedirectToAction("Member");
            }
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult Admin()
        {
            DateTime start = DateTime.Now;
            DateTime end = start.AddDays(10);

            AdminViewModel data = new AdminViewModel
            {
                CaseMakingCount = caseMakingRepository
                                    .GetCaseMakerDetail(x => x.EndDate >= start && x.EndDate <= end).Count(),
                CaseReviewCount = caseMakingRepository
                                    .GetCaseReviewerDetail(x => x.EndDate >= start && x.EndDate <= end).Count(),
                ExamMarkingCount = examCorrectorRepository
                                    .Get(x => x.Deadline.HasValue && x.Deadline >= start && x.Deadline <= end).Count(),
                ExamProctorCount = examReportRepository
                                    .Get(x => x.Description == null && x.Details == null && x.ExamScheduleLocationInvigilator.ExamScheduleLocation.ExamSchedule.ExamDate == start).Count()
            };

            return View(data);
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult CaseMaking()
        {
            DateTime start = DateTime.Now;
            DateTime end = start.AddDays(10);

            Session[Key.CASE_MAKER_DETAIL] = caseMakingRepository.GetCaseMakerDetail(x => x.EndDate >= start && x.EndDate <= end).ToList();

            return RedirectToAction("Tracking", "CaseMaking");
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult CaseReview()
        {
            DateTime start = DateTime.Now;
            DateTime end = start.AddDays(10);

            Session[Key.CASE_REVIEWER_DETAIL] = caseMakingRepository.GetCaseReviewerDetail(x => x.EndDate >= start && x.EndDate <= end).ToList();

            return RedirectToAction("ReviewTracking", "CaseMaking");
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult ExamMarking()
        {
            DateTime start = DateTime.Now;
            DateTime end = start.AddDays(10);

            Session[Key.EXAM_RESULT_TRACKING] = examCorrectorRepository.Get(x => x.Deadline.HasValue 
                                                        && x.Deadline >= start 
                                                        && x.Deadline <= end)
                                                    .Select(x => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule)
                                                    .Distinct()
                                                    .ToList();

            return RedirectToAction("Tracking", "Marking");
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult ExamProctor()
        {
            DateTime start = DateTime.Now;
            DateTime end = start.AddDays(10);

            Session[Key.REPORT_TRACKING] = examReportRepository.Get(x => x.Description == null 
                                                        && x.Details == null 
                                                        && x.ExamScheduleLocationInvigilator.ExamScheduleLocation.ExamSchedule.ExamDate == start)
                                                    .Select(x => x.ExamScheduleLocationInvigilator.ExamScheduleLocation.ExamSchedule)
                                                    .ToList();

            return RedirectToAction("Tracking", "ExamReport");
        }

        [AuthorizeUser(Type = "Member")]
        public async Task<ActionResult> Member()
        {
            Member member = (Member)Session[Key.USER];
            string memberId = member.Id;

            var endRangeDate = DateTime.Now.AddMinutes(15);
            var timeOfDay = DateTime.Now.TimeOfDay;
            short status = (short)ExamLogStatusDesc.EndExam;
            var examRegisDetails = examScheduleRegistrationRepository.GetRegistrationDetails(esrd =>
                    esrd.ExamScheduleRegistration.MemberId == member.Id &&
                    esrd.ExamScheduleLocation.ExamSchedule.ExamDate == endRangeDate.Date &&
                    esrd.ExamScheduleLocation.ExamSchedule.StartTime <= endRangeDate.TimeOfDay &&
                    esrd.ExamLogs.Where(y => y.StatusId == status).Count() <= 0
                ).Where(esrd => esrd.ExamScheduleLocation.ExamSchedule.GetRealEndTime(member.Id) >= timeOfDay).ToList();

            if (examRegisDetails.Where(x => x.ExamScheduleVerifications.Count() > 0 && x.ExamScheduleVerifications.LastOrDefault().Approved == 1).Count() > 0)
            {
                Session["IN EXAM"] = "EXAM";

                if (loginExamRepository.Get(x => x.MemberId == memberId).Count() > 0 && Request.Cookies["AuthId"] == null)
                {
                    //Session[Key.USER] = null;
                    //Session[Key.USER_NAME] = null;
                    //Session[Key.USER_PHOTO] = null;
                    //Session[Key.LOGIN_TYPE] = null;

                    //return Redirect(ConfigurationManager.AppSettings["URL"]);
                    Session["ALREADY EXAM"] = "Already Exam";
                }
                else if (Request.Cookies["AuthId"] != null)
                {
                    string temp = Request.Cookies["AuthId"].Value.ToString();

                    if (loginExamRepository.Get(x => x.MemberId == memberId).Count() > 0 && loginExamRepository.Get(x => x.MemberId == memberId && x.Token == temp).Count() <= 0)
                    {
                        //Session[Key.USER] = null;
                        //Session[Key.USER_NAME] = null;
                        //Session[Key.USER_PHOTO] = null;
                        //Session[Key.LOGIN_TYPE] = null;

                        //return Redirect(ConfigurationManager.AppSettings["URL"]);
                        Session["ALREADY EXAM"] = "Already Exam";
                    }
                }

                if (loginExamRepository.Get(x => x.MemberId == memberId).Count() <= 0)
                {
                    Session["ALREADY EXAM"] = null;

                    string token = (DateTime.Now.ToString() + member.Id).ToSHA1();
                    Response.Cookies["AuthId"].Value = token;
                    //Response.Cookies["AuthId"].Expires = DateTime.Now.Date.Add(examRegisDetails.OrderBy(x => x.ExamScheduleLocation.ExamSchedule.StartTime).FirstOrDefault().ExamScheduleLocation.ExamSchedule.EndTime);
                    Response.Cookies["AuthId"].Expires = DateTime.Now.AddMinutes(Session.Timeout);

                    LoginExam loginExam = new LoginExam();
                    loginExam.MemberId = member.Id;
                    loginExam.Token = token;
                    //loginExam.Expire = DateTime.Now.Date.Add(examRegisDetails.OrderBy(x => x.ExamScheduleLocation.ExamSchedule.StartTime).FirstOrDefault().ExamScheduleLocation.ExamSchedule.EndTime);
                    loginExam.Expire = DateTime.Now.AddMinutes(Session.Timeout);
                    loginExamRepository.Add(loginExam);
                }

                return RedirectToAction("Intro", "Exam");
            }
            else
            {
                Session["IN EXAM"] = null;
                Session["ALREADY EXAM"] = null;

                foreach (var item in loginExamRepository.Get(x => x.MemberId == memberId).ToList())
                {
                    loginExamRepository.Delete(item);
                }
                Response.Cookies["AuthId"].Expires = DateTime.Now.AddDays(-1);
            }
            
            DateTime now = DateTime.Now.Date;
            DateTime end = DateTime.Now.Date.AddDays(14);

            MemberViewModel data = new MemberViewModel
            {
                MemberName = member.Name,
                RegisteredExamSchedule = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == member.Id &&
                                            x.ExamScheduleVerifications.Count() > 0 &&
                                            x.ExamScheduleVerifications.OrderByDescending(y => y.Date).FirstOrDefault().Approved == 1)
                                            .Select(x => x.ExamScheduleLocation)
                                            .Count(),
                PassedExamSchedule = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == member.Id &&
                                            x.ExamScheduleVerifications.Count() > 0 &&
                                            x.ExamScheduleVerifications.OrderByDescending(y => y.Date).FirstOrDefault().Approved == 1 &&
                                            x.Yudisiums.Count() > 0 && x.Yudisiums.OrderByDescending(y => y.Date).FirstOrDefault().Approved == 1)
                                            .Where(x => IsPass(x.ExamScheduleLocation.ExamScheduleId, x.ExamScheduleRegistration.MemberId))
                                            .Select(x => x.ExamScheduleLocation).Count(),
                FailedExamSchedule = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == member.Id &&
                                            x.ExamScheduleVerifications.Count() > 0 &&
                                            x.ExamScheduleVerifications.OrderByDescending(y => y.Date).FirstOrDefault().Approved == 1 &&
                                            x.Yudisiums.Count() > 0 && x.Yudisiums.OrderByDescending(y => y.Date).FirstOrDefault().Approved == 1)
                                            .Where(x => !IsPass(x.ExamScheduleLocation.ExamScheduleId, x.ExamScheduleRegistration.MemberId))
                                            .Select(x => x.ExamScheduleLocation).Count(),
                ScheduledExamSchedule = examScheduleRepository.GetLocations(x =>
                                        (x.ExamSchedule.ExamDate > now && x.ExamSchedule.ExamDate <= end) &&
                                        (x.ExamScheduleRegistrationDetails.Where(y => y.ExamScheduleRegistration.MemberId == memberId).Count() <= 0))
                                        .Where(x => examScheduleRegistrationRepository.GetRegistrationDetails(y =>
                                            y.ExamScheduleRegistration.MemberId == memberId &&
                                            y.ExamScheduleLocation.ExamSchedule.CourseId == x.ExamSchedule.CourseId &&
                                            y.ExamScheduleLocation.ExamSchedule.ExamDate >= DateTime.Now
                                        ).Count() <= 0)
                                        .Select(x => x.ExamSchedule)
                                        .Distinct()
                                        .Sum(x => x.ExamScheduleLocations.Count() * x.Course.Certification.CertificationMembershipTypes.Count()),
                CloseExamSchedule = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == member.Id &&
                                            x.ExamScheduleVerifications.Count() > 0 &&
                                            x.ExamScheduleVerifications.OrderByDescending(y => y.Date).FirstOrDefault().Approved == 1)
                                            .Where(x => x.ExamScheduleLocation.ExamSchedule.ExamDate.Add(x.ExamScheduleLocation.ExamSchedule.StartTime) >= DateTime.Now
                                            && x.ExamScheduleLocation.ExamSchedule.ExamDate.Add(x.ExamScheduleLocation.ExamSchedule.StartTime) <= DateTime.Now.AddDays(7))
                                            .OrderBy(x => x.ExamScheduleLocation.ExamSchedule.ExamDate.Add(x.ExamScheduleLocation.ExamSchedule.StartTime))
                                            .FirstOrDefault(),
                Request = Request
            };

            return View(data);
        }

        [AuthorizeUser(Type = "Member")]
        public bool IsPass(int scheduleId, string memberId)
        {
            Models.ExamResult examResult = examResultRepository.Get(x => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId
                && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId
            ).OrderBy(x => x.Id).LastOrDefault() ?? new Models.ExamResult { IsPass = 0 };

            return examResult.IsPass == 1 ? true : false;
            //int courseId = examScheduleRegistrationRepository.GetRegistrationDetails(x =>
            //    x.ExamScheduleLocation.ExamScheduleId == scheduleId).FirstOrDefault().ExamScheduleLocation.ExamSchedule.CourseId;

            //ExamCase tempExamCase = examCaseRepository.Get(x => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId
            //    && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId
            //).FirstOrDefault();

            //CaseSetting caseSetting = caseSettingRepository.Get(x => x.CourseId == courseId).Where(x =>
            //    (x.UsedUntil != null && tempExamCase != null && x.UsedUntil > tempExamCase.GeneratedAt) || x.ValidTo == null)
            //    .OrderBy(x => x.UsedUntil).ThenBy(x => x.Id)
            //    .LastOrDefault();

            ////CaseSetting caseSetting = caseSettingRepository.Get(x => x.CourseId == courseId)
            ////        .FirstOrDefault();

            //int score = GetScore(scheduleId, memberId);
            //int pass = caseSetting.PassingGrade;

            //return pass <= score;
        }

        [AuthorizeUser(Type = "Member")]
        public int GetScore(int scheduleId, string memberId)
        {
            ExamResult examResult = examResultRepository.Get(x => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId
                && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId
            ).OrderBy(x => x.Id).LastOrDefault() ?? new ExamResult { TotalScore = 0 };

            return examResult.TotalScore;
            //Models.ExamSchedule examSchedule = examScheduleRepository.Find(scheduleId);
            //int maxScore = 0;

            //List<User> users = new List<User>();
            //users.Add(new User { Id = -1 });

            ////foreach (var i in (examSchedule.Users.ToList().Count() > 0 ? examSchedule.Users.ToList() : users.ToList()))
            //List<ExamCorrector> examCorrectors = examCorrectorRepository.Get(x => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId
            //    && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId
            //).ToList();

            //ExamCorrector temp = examCorrectors.LastOrDefault();

            //List<User> correctors = examCorrectors.Count() == examSchedule.Course
            //    .CourseHistories.Where(x => (x.ValidTo != null && temp != null && x.ValidTo > temp.GeneratedAt)
            //        || x.ValidTo == null).OrderBy(x => x.Id).FirstOrDefault().CorrectorCount ? examCorrectors.Select(x => x.User).Distinct().ToList() : new List<Models.User>();

            //foreach (var i in (correctors.Count() > 0 ? correctors : users.ToList()))
            //{
            //    int courseId = examScheduleRegistrationRepository.GetRegistrationDetails(x =>
            //        x.ExamScheduleLocation.ExamScheduleId == scheduleId).FirstOrDefault().ExamScheduleLocation.ExamSchedule.CourseId;

            //    ExamCase tempExamCase = examCaseRepository.Get(x => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId
            //        && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId
            //    ).FirstOrDefault();

            //    List<CaseSettingDetail> caseSettings = caseSettingRepository.Get(x => x.CourseId == courseId).Where(x =>
            //        (x.ValidTo != null && tempExamCase != null && x.ValidTo > tempExamCase.GeneratedAt) || x.ValidTo == null)
            //        .OrderBy(x => x.Id)
            //        .FirstOrDefault().CaseSettingDetails
            //        .ToList();

            //    //List<CaseSettingDetail> caseSettings = caseSettingRepository.GetCaseSettingDetails(x =>
            //    //        x.CaseSetting.CourseId == courseId).ToList();
            //    float totalDuration = caseSettings.Sum(x => x.Duration);

            //    float score = 0;
            //    foreach (var it in caseSettings.Select(x => x.CaseType).Distinct().ToList())
            //    {
            //        float total = 0;

            //        List<ExamCase> examCases = examCaseRepository.Get(x =>
            //            x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId
            //            && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId
            //            && x.Case.CaseMakerDetail.CaseMaking.CaseTypeId == it.Id
            //        ).ToList();

            //        float duration = caseSettings.Where(x => x.CaseTypeId == it.Id)
            //            .FirstOrDefault().Duration;

            //        foreach (var item in examCases)
            //        {
            //            if (item.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "pilihan ganda")
            //            {
            //                total += item.ExamAnswers.Where(x => x.MemberId == memberId).Count() <= 0 ? 0 : (item.Case.CaseChoiceId == item.ExamAnswers.Where(x => x.MemberId == memberId).LastOrDefault().AnswerChoiceId ? 100 : 0);
            //            }
            //            else if (i.Id > -1)
            //            {
            //                int id = item.Id;
            //                int userid = i.Id;
            //                if (examScoreRepository.Get(x => x.ExamCaseId == id && x.MemberId == memberId && x.CorrectorId == userid).Count() <= 0)
            //                {
            //                    return -1;
            //                }
            //                total += examScoreRepository.Get(x => x.MemberId == memberId && x.ExamCaseId == id && x.CorrectorId == userid).Count() <= 0 ? 0 :
            //                    examScoreRepository.Get(x => x.MemberId == memberId && x.ExamCaseId == id && x.CorrectorId == userid).OrderBy(x => x.Date).LastOrDefault().Score;
            //            }
            //        }
            //        score += ((total / (float)examCases.Count()) * (duration / totalDuration));
            //    }

            //    maxScore = maxScore < (int)Math.Ceiling(score) ? (int)Math.Ceiling(score) : maxScore;
            //}

            //return maxScore;
        }

        [AuthorizeUser(Type = "Tutor")]
        public ActionResult Tutor()
        {
            User u = (User)Session[Key.USER];

            if (u.UserTypeDetails.Where(x => x.UserType.Name.ToLower() == "pembuat soal").Count() > 0)
            {
                return RedirectToAction("CaseMaking", "CaseMaking");
            }
            else if (u.UserTypeDetails.Where(x => x.UserType.Name.ToLower() == "korektor").Count() > 0)
            {
                return RedirectToAction("Index", "Marking");
            }
            else if (u.UserTypeDetails.Where(x => x.UserType.Name.ToLower() == "pengawas ujian").Count() > 0)
            {
                return RedirectToAction("Index", "ExamReport");
            }
            else
            {
                return View();
            }
        }

        [AuthorizeUser(Type = "Reviewer")]
        public ActionResult Reviewer()
        {
            return RedirectToAction("CaseReview", "CaseMaking");
        }

        [AuthorizeUser(Type = "Admin")]
        public async Task<ActionResult> Remove(string code, string name)
        {
            string status = (await paymentWebService.DeletePayment(Request, code, name)).ToString();
            return Content(status);
        }
    }
}