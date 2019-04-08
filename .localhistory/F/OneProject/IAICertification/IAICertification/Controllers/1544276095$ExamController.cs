using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Extensions;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.Exam;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using static IAICertification.Extensions.Enums;

namespace IAICertification.Controllers
{
    public class ExamController : BaseController
    {
        private CertificationRepository certificationRepository;
        private ExamScheduleRepository examScheduleRepository;
        private CaseSettingRepository caseSettingRepository;
        private UserRepository userRepository;
        private ExamCaseRepository examCaseRepository;
        private ExamLogRepository examLogRepository;
        private ExamScheduleRegistrationRepository examScheduleRegistrationRepository;
        private ExamAnswerRepository examAnswerRepository;
        private RegionRepository regionRepository;
        private LoginExamRepository loginExamRepository;

        public ExamController()
        {
            certificationRepository = CertificationRepository.GetInstance();
            examScheduleRepository = ExamScheduleRepository.GetInstance();
            caseSettingRepository = CaseSettingRepository.GetInstance();
            userRepository = UserRepository.GetInstance();
            examCaseRepository = ExamCaseRepository.GetInstance();
            examLogRepository = ExamLogRepository.GetInstance();
            examScheduleRegistrationRepository = ExamScheduleRegistrationRepository.GetInstance();
            examAnswerRepository = ExamAnswerRepository.GetInstance();
            regionRepository = RegionRepository.GetInstance();
            loginExamRepository = LoginExamRepository.GetInstance();
        }

        [AuthorizeUser (Type = "Member")]
        public ActionResult Index()
        {
            return RedirectToAction("Intro");
        }

        [AuthorizeUser(Type = "Member")]
        public ActionResult Intro()
        {
            var member = (Member)Session[Key.USER];
            string memberId = member.Id;
            var endRangeDate = DateTime.Now.AddMinutes(15);
            var now = DateTime.Now.TimeOfDay;
            short status = (short)ExamLogStatusDesc.EndExam;
            var examRegisDetails = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == member.Id
                                && x.ExamScheduleLocation.ExamSchedule.ExamDate == endRangeDate.Date
                                && x.ExamScheduleLocation.ExamSchedule.StartTime <= endRangeDate.TimeOfDay
                                && x.ExamScheduleLocation.ExamSchedule.EndTime >= now
                                && x.ExamLogs.Where(y => y.StatusId == status).Count() <= 0);

            if (examRegisDetails.Where(x => x.ExamScheduleVerifications.Count() > 0 && x.ExamScheduleVerifications.LastOrDefault().Approved == 1).Count() <= 0)
            {
                Session["IN EXAM"] = null;
                Session["ALREADY EXAM"] = null;

                foreach (var item in loginExamRepository.Get(x => x.MemberId == memberId).ToList())
                {
                    loginExamRepository.Delete(item);
                }
                Response.Cookies["AuthId"].Expires = DateTime.Now.AddDays(-1);

                return View();
            }

            Session["IN EXAM"] = "EXAM";

            if (loginExamRepository.Get(x => x.MemberId == memberId).Count() > 0 && Request.Cookies["AuthId"] == null)
            {
                //Session[Key.USER] = null;
                //Session[Key.USER_NAME] = null;
                //Session[Key.USER_PHOTO] = null;
                //Session[Key.LOGIN_TYPE] = null;

                //return Redirect(ConfigurationManager.AppSettings["URL"]);
                Session["ALREADY EXAM"] = "Already Exam";

                return View();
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

                    return View();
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

            var examRegisDetail = examRegisDetails.OrderBy(erd => erd.ExamScheduleLocation.ExamSchedule.StartTime).First();

            int examScheduleId = examRegisDetail.ExamScheduleLocation.ExamScheduleId;
            var examCases = examCaseRepository.Get(x => x.ExamScheduleRegistrationDetailId == examRegisDetail.Id).ToList();
            var data = new IntroViewModel
            {
                cases = caseSettingRepository.GetCaseSettingDetails(
                    x => x.CaseSetting.CourseId == examRegisDetail.ExamScheduleLocation.ExamSchedule.CourseId)
                    .ToDictionary(x => x.CaseType.Name, x => x.CaseSettingDetailDifficulties.Sum(y => y.CaseCount)),
                registrationDetail = examRegisDetail,
                memberType = examRegisDetail.ExamScheduleRegistration.MembershipType
            };

            int next = examLogRepository.Get(x => x.StatusId == (short)ExamLogStatusDesc.Introduction
                                    && x.ExamScheduleRegistrationDetailId == examRegisDetail.Id).Count();
            if (next > 0)
            {
                next = examLogRepository.Get(x => x.StatusId == (short)ExamLogStatusDesc.Agreed
                                        && x.ExamScheduleRegistrationDetailId == examRegisDetail.Id).Count();
                if (next > 0)
                {
                    return RedirectToAction("Examination");
                }

                return Redirect(Url.Action("Rule") + "?Id=" + examRegisDetail.Id);
            }

            if (examRegisDetail.ExamScheduleLocation.ExamSchedule.StartTime > DateTime.Now.TimeOfDay)
            {
                return View(data);
            }

            AddExamLog((short)ExamLogStatusDesc.Introduction, examRegisDetail.Id);

            return View(data);
        }

        [HttpPost]
        [AuthorizeUser(Type = "Member")]
        public ActionResult Eligible()
        {
            int examRegisId = Request["Id"] == null ? 0 : int.Parse(Request["Id"]);
            if (examRegisId == 0)
                return ResponseJson("redirect", "/");

            ExamScheduleRegistrationDetail detail = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.Id == examRegisId).FirstOrDefault();

            if (detail.ExamScheduleLocation.ExamSchedule.StartTime > DateTime.Now.TimeOfDay)
            {
                return ResponseJson("error", "Ujian anda belum dimulai");
            }

            ExamScheduleVerification verification = detail == null ? null : detail.ExamScheduleVerifications.OrderBy(x => x.Date).LastOrDefault();

            if (verification == null)
                return ResponseJson("error", "Registrasi ujian belum diverifikasi");
            else if (verification.Approved != 1)
                return ResponseJson("error", "Registrasi ujian belum diterima");

            return ResponseJson("redirect", Url.Action("Rule") + "?Id=" + examRegisId);
        }

        [HttpPost]
        [AuthorizeUser(Type = "Member")]
        public ActionResult IsExam()
        {
            var member = (Member)Session[Key.USER];
            var endRangeDate = DateTime.Now.AddMinutes(15);
            var now = DateTime.Now.TimeOfDay;
            short status = (short)ExamLogStatusDesc.EndExam;
            var examRegisDetails = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == member.Id
                                && x.ExamScheduleLocation.ExamSchedule.ExamDate == endRangeDate.Date
                                && x.ExamScheduleLocation.ExamSchedule.StartTime <= endRangeDate.TimeOfDay
                                && x.ExamScheduleLocation.ExamSchedule.EndTime >= now
                                && x.ExamLogs.Where(y => y.StatusId == status).Count() <= 0);

            if (examRegisDetails.Where(x => x.ExamScheduleVerifications.Count() > 0 && x.ExamScheduleVerifications.LastOrDefault().Approved == 1).Count() > 0)
            {
                return ResponseJson("redirect", Url.Action("Intro"));
            }
            else
            {
                return ResponseJson("error", "Anda tidak memiliki jadwal ujian saat ini");
            }
        }

        [AuthorizeUser(Type = "Member")]
        public ActionResult Rule()
        {
            int examRegisId = Request["Id"] == null ? 0 : int.Parse(Request["Id"]);
            if (examRegisId == 0)
                return ResponseJson("redirect", "/");

            var data = new RuleViewModel
            {
                examId = examRegisId,
                rules = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.Id == examRegisId).FirstOrDefault()
                        .ExamScheduleLocation.ExamSchedule.Course.Certification.Rule
            };

            AddExamLog((short)ExamLogStatusDesc.Agreed, examRegisId);

            return View(data);
        }

        [AuthorizeUser(Type = "Member")]
        public void AddExamLog(short status, int id)
        {
            if (examLogRepository.Get(x => x.ExamScheduleRegistrationDetailId == id
                        && x.StatusId == status).Count() <= 0)
            {
                ExamLog log = new ExamLog
                {
                    ExamScheduleRegistrationDetailId = id,
                    StatusId = status,
                    Time = DateTime.Now
                };

                examLogRepository.Add(log);
            }
        }

        [AuthorizeUser(Type = "Member")]
        public ActionResult Examination(int caseType = 0, int caseNumber = 0)
        {
            var member = (Member)Session[Key.USER];
            var endRangeDate = DateTime.Now.AddMinutes(15);
            TimeSpan time = DateTime.Now.TimeOfDay;
            short status = (short)ExamLogStatusDesc.EndExam;
            ExamScheduleRegistrationDetail examRegisDetail = null;

            var now = DateTime.Now.TimeOfDay;

            if (Session[Key.EXAM_REGISTRATION_DETAIL_ID] == null)
            {
                var examRegisDetails = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == member.Id
                                   && x.ExamScheduleLocation.ExamSchedule.ExamDate == endRangeDate.Date
                                   && x.ExamScheduleLocation.ExamSchedule.StartTime <= endRangeDate.TimeOfDay
                                   && x.ExamScheduleLocation.ExamSchedule.EndTime >= now
                                   && x.ExamLogs.Where(y => y.StatusId == status).Count() <= 0);

                if (examRegisDetails.Count == 0)
                    return Redirect("/");

                //examRegisDetail = examRegisDetails.FirstOrDefault(erd => erd.ExamScheduleLocation.ExamSchedule.EndTime < time);
                examRegisDetail = examRegisDetails.FirstOrDefault();

                ExamScheduleVerification verification = examRegisDetail == null ? null : examRegisDetail.ExamScheduleVerifications.OrderBy(x => x.Date).LastOrDefault();
                if (verification == null)
                    return Redirect("/");
                else if (verification.Approved != 1)
                    return Redirect("/");

                Session[Key.EXAM_REGISTRATION_DETAIL_ID] = examRegisDetail.Id;
            }
            else
            {
                int examRegisDetailId = (int)Session[Key.EXAM_REGISTRATION_DETAIL_ID];
                examRegisDetail = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.Id == examRegisDetailId).FirstOrDefault();
                if (examRegisDetail.ExamScheduleRegistration.MemberId != member.Id ||
                    examRegisDetail.ExamScheduleLocation.ExamSchedule.EndTime < time)
                {
                    var a = (examRegisDetail.ExamScheduleRegistration.MemberId != member.Id);
                    var b = (examRegisDetail.ExamScheduleLocation.ExamSchedule.EndTime < time);

                    Session["IN EXAM"] = null;
                    Session["ALREADY EXAM"] = null;

                    string memberId = member.Id;
                    foreach (var item in loginExamRepository.Get(x => x.MemberId == memberId).ToList())
                    {
                        loginExamRepository.Delete(item);
                    }
                    Response.Cookies["AuthId"].Expires = DateTime.Now.AddDays(-1);

                    return RedirectPermanent("/Exam/Detail");
                }
            }

            var data = new ExamViewModel
            {
                Member = (Member)Session[Key.USER],
                registrationDetail = examRegisDetail,
            };

            if (examRegisDetail.ExamScheduleLocation.ExamSchedule.StartTime <= time)
            {
                //int Id = examRegisDetail.ExamScheduleLocation.ExamScheduleId;

                //var examHeaders = examCaseRepository
                //    .Get(x => x.ExamScheduleRegistrationDetailId == examRegisDetail.Id)
                //    .ToList();

                var nowTimeSpan = (DateTime.Now - DateTime.Today);

                int minutes = examRegisDetail.ExamScheduleLocation.ExamSchedule.Course.CaseSettings.FirstOrDefault().CaseSettingDetails.Sum(x => x.Duration);

                data.end = examRegisDetail.ExamScheduleLocation.ExamSchedule.ExamDate.Add(
                    examRegisDetail.ExamScheduleLocation.ExamSchedule.StartTime.Add(new TimeSpan(0, minutes, 0)).Add());

                data.cases = examRegisDetail.ExamCases.Count() <= 0 ? new List<ExamCase>() : examRegisDetail.ExamCases.ToList();

                if (Session["JUST ANSWERED"] != null)
                {
                    ExamCase caseTemp = data.cases.Where(x => x.Id == Int32.Parse(Session["JUST ANSWERED"].ToString())).FirstOrDefault();
                    caseType = data.cases.Where(x => x.Id == Int32.Parse(Session["JUST ANSWERED"].ToString())).FirstOrDefault().Case.CaseMakerDetail.CaseMaking.CaseTypeId;
                    caseNumber = data.cases.Where(x => x.Case.CaseMakerDetail.CaseMaking.CaseTypeId == caseType).ToList().IndexOf(caseTemp) + 1;

                    Session["JUST ANSWERED"] = null;
                }

                if (caseType == 0 || caseNumber == 0)
                {
                    data.Case = data.cases.FirstOrDefault();
                }
                else
                {
                    data.Case = data.cases
                        .Where(x => x.Case.CaseMakerDetail.CaseMaking.CaseTypeId == caseType)
                        .ElementAt(caseNumber - 1);
                }

                AddExamLog((short)ExamLogStatusDesc.EnterExam, examRegisDetail.Id);
            }
            else
            {
                var logs = examLogRepository.Get(x => x.ExamScheduleRegistrationDetailId == examRegisDetail.Id).ToList();

                foreach (var item in logs)
                {
                    examLogRepository.Delete(item);
                }

                return Redirect("/");
            }


            return View(data);
        }

        [HttpPost]
        [AuthorizeUser(Type = "Member")]
        public ActionResult Examination(ExamPostViewModel data)
        {
            if (data.answers == null || data.answers.Count() <= 0)
                return ResponseJson("redirect", Url.Action("Examination"));

            ExamSchedule examSchedule = examCaseRepository.Find(data.answers.FirstOrDefault().Key).ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule;
            DateTime end = examSchedule.ExamDate.Date.Add(examSchedule.EndTime);

            if (DateTime.Now > end.AddSeconds(30))
                return ResponseJson("redirect", Url.Action("Examination"));

            var answers = data.answers;
            var answerTime = DateTime.Now;
            var member = (Member)Session[Key.USER];
            var examAnswers = new List<ExamAnswer>();

            if (answers != null)
            {
                foreach (KeyValuePair<int, string> answer in answers)
                {
                    var examAnswer = new ExamAnswer
                    {
                        ExamCaseId = answer.Key,
                        MemberId = member.Id,
                        Time = answerTime,
                    };
                    int choice;
                    if (int.TryParse(answer.Value, out choice))
                        examAnswer.AnswerChoiceId = choice;
                    else
                        examAnswer.Answer = answer.Value;
                    examAnswers.Add(examAnswer);
                }
            }

            foreach (var item in examAnswers)
            {
                if (examAnswerRepository.Get(x => x.ExamCaseId == item.ExamCaseId && x.MemberId == item.MemberId).Count() > 0)
                {
                    if ((item.Answer != null && item.Answer != "") || (item.AnswerChoiceId != null && item.AnswerChoiceId != 0))
                    {
                        ExamAnswer examAnswer = examAnswerRepository.Get(x => x.ExamCaseId == item.ExamCaseId && x.MemberId == item.MemberId).FirstOrDefault();
                        examAnswer.Answer = item.Answer;
                        examAnswer.AnswerChoiceId = item.AnswerChoiceId;
                        examAnswer.Time = item.Time;

                        examAnswerRepository.Update(examAnswer);
                    }
                }
                else
                {
                    if ((item.Answer != null && item.Answer != "") || (item.AnswerChoiceId != null && item.AnswerChoiceId != 0))
                        examAnswerRepository.Add(item);
                }
            }

            if (examAnswers.Count() > 0)
            {
                Session["JUST ANSWERED"] = examAnswers.FirstOrDefault().ExamCaseId;
            }

            ExamCase temp = examCaseRepository.Find(examAnswers.FirstOrDefault().ExamCaseId);
            int caseTypeId = temp.Case.CaseMakerDetail.CaseMaking.CaseTypeId;

            return ResponseJson("redirect", Url.Action("Examination") + "?caseType=" + caseTypeId + "&caseNumber=" + (temp.ExamScheduleRegistrationDetail.ExamCases.Where(x => x.Case.CaseMakerDetail.CaseMaking.CaseTypeId == caseTypeId).ToList().IndexOf(temp) + 1));
        }

        [AuthorizeUser(Type = "Tutor")]
        public ActionResult Report()
        {
            var member = (User)Session[Key.USER];
            var user = userRepository.Get(x => x.Id == member.Id).FirstOrDefault();

            var examLocations = examScheduleRepository.GetLocations(esl => esl.ExamScheduleLocationInvigilators.Select(us => us.UserId).Contains(user.Id) &&
                esl.ExamSchedule.ExamDate == DateTime.Now.Date && esl.ExamSchedule.EndTime <= DateTime.Now.TimeOfDay)
                .ToList();

            if (examLocations.Count == 0)
                return Redirect("/");

            var data = new ReportViewModel
            {
                certifications = certificationRepository.Get(),
                examLocation = examLocations.First()
            };
            return View(data);
        }

        [AuthorizeUser(Type = "Member")]
        public ActionResult Detail()
        {
            Dictionary<string, KeyValuePair<int, int>> data = new Dictionary<string, KeyValuePair<int, int>>();

            int id = Session[Key.EXAM_REGISTRATION_DETAIL_ID] == null ? -1 : (int)Session[Key.EXAM_REGISTRATION_DETAIL_ID];

            ExamScheduleRegistrationDetail examScheduleRegistrationDetail = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.Id == id).FirstOrDefault();

            if (examScheduleRegistrationDetail == null)
            {
                return RedirectToAction("Intro", "Exam");
            }

            int courseId = examScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.CourseId;
            CaseSetting caseSetting = caseSettingRepository.Get(x => x.CourseId == courseId).FirstOrDefault();

            foreach (var item in caseSetting.CaseSettingDetails)
            {
                int caseCount = item.CaseSettingDetailDifficulties.Sum(x => x.CaseCount);

                string memberId = ((Member)Session[Key.USER]).EmailIAI;

                int answerCount = examScheduleRegistrationDetail.ExamCases
                    .Where(x => x.Case.CaseMakerDetail.CaseMaking.CaseTypeId == item.CaseTypeId)
                    .SelectMany(x => x.ExamAnswers)
                    .Where(x => x.MemberId == memberId)
                    .Count();

                data.Add(item.CaseType.Name, new KeyValuePair<int, int>(answerCount, caseCount));
            }

            DetailViewModel detailViewModel = new DetailViewModel
            {
                ExamDetails = data
            };

            Session[Key.EXAM_REGISTRATION_DETAIL_ID] = null;

            return View(detailViewModel);
        }

        public ActionResult FinishExam(int detailId)
        {
            ExamLog log = new ExamLog();
            log.ExamScheduleRegistrationDetailId = detailId;
            log.StatusId = (short)ExamLogStatusDesc.EndExam;
            log.Time = DateTime.Now;
            examLogRepository.Add(log);

            Session["IN EXAM"] = null;
            Session["ALREADY EXAM"] = null;

            Member member = (Member)Session[Key.USER];
            string memberId = member.Id;
            foreach (var item in loginExamRepository.Get(x => x.MemberId == memberId).ToList())
            {
                loginExamRepository.Delete(item);
            }
            Response.Cookies["AuthId"].Expires = DateTime.Now.AddDays(-1);

            return ResponseJson("successAndRedirect", "Ujian anda sudah selesai", Url.Action("Detail", "Exam"));
        }

        [AuthorizeUser(Type = "Tutor")]
        public JsonResult GetReport(int examLocationId)
        {
            var location = examScheduleRepository.GetLocations(x => x.Id == examLocationId).FirstOrDefault();
            var data = JsonSerialize(location);
            return Json(data, JsonRequestBehavior.AllowGet);
        }
        
        [HttpPost]
        [AuthorizeUser(Type = "Tutor")]
        public ActionResult GetByCourseAndDate(int id, DateTime date)
        {
            var schedules = examScheduleRepository.Get(s => s.CourseId == id)
                .Where(x => x.ExamDate.ToShortDateString() == date.Date.ToShortDateString())
                .Select(x => new
                {
                    x.Id,
                    StartTime = x.StartTime.ToTime(),
                    EndTime = x.EndTime.ToTime()
                });
            var data = JsonSerialize(schedules);

            return ResponseJson("success", data);
        }
    }
}