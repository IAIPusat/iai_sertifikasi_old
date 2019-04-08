using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Extensions;
using IAICertification.Helpers;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.Exam;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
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

        [AuthorizeUser(Type = "Member")]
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
                                && x.ExamLogs.Where(y => y.StatusId == status).Count() <= 0)
                                .Where(x => x.ExamScheduleLocation.ExamSchedule.GetRealEndTime(member.Id) >= now).ToList();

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
            var tempExamCase = examCases.FirstOrDefault();
            var data = new IntroViewModel
            {
                cases = caseSettingRepository.Get(x => x.CourseId == examRegisDetail.ExamScheduleLocation.ExamSchedule.CourseId).Where(x =>
                    (x.ValidTo != null && tempExamCase != null && x.ValidTo > tempExamCase.GeneratedAt) || x.ValidTo == null)
                    .OrderBy(x => x.Id)
                    .FirstOrDefault().CaseSettingDetails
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

            return View(data);
        }

        [AuthorizeUser(Type = "Member")]
        public bool IsValidIp(string ip, int locationId)
        {
            Location location = regionRepository.GetLocations(x => x.Id == locationId).FirstOrDefault();

            if (location == null) return false;

            string[] ips = (location.IpAddress ?? "").Split(',');
            bool valid = false;

            foreach (var temp in ips)
            {
                string[] temps = temp.Split('-');
                if (temps.Length == 2)
                {
                    valid = valid || IpAddressHelper.InRange(ip, temps[0], temps[1]);
                }
                else if (temps.Length == 1)
                {
                    valid = valid || IpAddressHelper.InRange(ip, temps[0], temps[0]);
                }
            }

            return valid;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Member")]
        public ActionResult Eligible()
        {
            int examRegisId = Request["Id"] == null ? 0 : int.Parse(Request["Id"]);
            if (examRegisId == 0)
                return ResponseJson("redirect", "/");

            ExamScheduleRegistrationDetail detail = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.Id == examRegisId).FirstOrDefault();

            if (detail.ExamScheduleLocation.IsIpAddressActive == 1 && !IsValidIp(Request.UserHostAddress, detail.ExamScheduleLocation.LocationId))
            {
                return ResponseJson("error", "Harap pastikan lokasi ujian anda sudah benar");
            }

            if (detail.ExamScheduleLocation.ExamSchedule.StartTime >= DateTime.Now.TimeOfDay)
            {
                return ResponseJson("error", "Ujian anda belum dimulai");
            }

            ExamScheduleVerification verification = detail == null ? null : detail.ExamScheduleVerifications.OrderBy(x => x.Date).LastOrDefault();

            if (verification == null)
                return ResponseJson("error", "Registrasi ujian belum diverifikasi");
            else if (verification.Approved != 1)
                return ResponseJson("error", "Registrasi ujian belum diterima");

            if (IsNeedSynchronize(examRegisId))
                return ResponseJson("error", "Maaf soal ujian ada belum lengkap, silahkan tanyakan pada pengawas ujian anda");

            return ResponseJson("redirect", Url.Action("Examination"));
        }

        [AuthorizeUser(Type = "Member")]
        public bool IsNeedSynchronize(int registrationDetailId)
        {
            ExamScheduleRegistrationDetail item = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.Id == registrationDetailId).FirstOrDefault();

            if (item.ExamCases.Count() <= 0)
            {
                return true;
            }

            ExamSchedule examSchedule = item.ExamScheduleLocation.ExamSchedule;

            ExamCase tempExamCase = item.ExamCases.LastOrDefault();
            CaseSetting caseSetting = caseSettingRepository.Get(x => x.CourseId == examSchedule.CourseId)
                .Where(x => (x.ValidTo != null && tempExamCase != null && x.ValidTo > tempExamCase.GeneratedAt) || x.ValidTo == null)
                .OrderBy(x => x.Id)
                .FirstOrDefault();

            //if ((examSchedule.ExamDate > DateTime.Now.Date
            //    && examSchedule.ExamScheduleLocations.SelectMany(x => x.ExamScheduleRegistrationDetails.Where(y => y.ExamScheduleVerifications.Count() > 0 && y.ExamScheduleVerifications.LastOrDefault().Approved == 1)).Sum(x => x.ExamCases.Count()) <= 0
            //    && examSchedule.ExamScheduleLocations.Sum(x => x.ExamScheduleRegistrationDetails.Where(y => y.ExamScheduleVerifications.Count() > 0 && y.ExamScheduleVerifications.LastOrDefault().Approved == 1).Count()) > 0) || caseSetting == null)
            //{
            //    return true;
            //}

            //foreach (var item in examSchedule.ExamScheduleLocations.SelectMany(x => x.ExamScheduleRegistrationDetails.Where(y => y.ExamScheduleVerifications.Count() > 0 && y.ExamScheduleVerifications.LastOrDefault().Approved == 1)).ToList())
            //{


            foreach (var item1 in caseSetting.CaseSettingDetails)
            {
                foreach (var item2 in item1.CaseSettingDetailDifficulties)
                {
                    var temp = item.ExamCases.Where(x => x.Case.CaseDifficultyId == item2.CaseDifficultyId && x.Case.CaseMakerDetail.CaseMaking.CaseTypeId == item1.CaseTypeId).ToList();

                    if (item.ExamCases.Count() > 0 &&
                        item.ExamCases.Where(x => x.Case.CaseDifficultyId == item2.CaseDifficultyId && x.Case.CaseMakerDetail.CaseMaking.CaseTypeId == item1.CaseTypeId).Count() != item2.CaseCount)
                    {
                        return true;
                    }
                }
            }
            //}

            return false;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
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
                                && x.ExamLogs.Where(y => y.StatusId == status).Count() <= 0)
                                .Where(x => x.ExamScheduleLocation.ExamSchedule.GetRealEndTime(member.Id) >= now);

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

            int next = examLogRepository.Get(x => x.StatusId == (short)ExamLogStatusDesc.Agreed
                                    && x.ExamScheduleRegistrationDetailId == examRegisId).Count();
            if (next > 0)
            {
                return RedirectToAction("Examination");
            }

            var data = new RuleViewModel
            {
                examId = examRegisId,
                rules = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.Id == examRegisId).FirstOrDefault()
                        .ExamScheduleLocation.ExamSchedule.Course.Certification.Rule
            };

            AddExamLog((short)ExamLogStatusDesc.Introduction, examRegisId);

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


        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Member")]
        public ActionResult GetDuration(int detailId, string memberId)
        {
            ExamSchedule examSchedule = examScheduleRepository.Find(detailId);
            DateTime end = examSchedule.ExamDate.Add(examSchedule.GetRealEndTime(memberId));
            DateTime now = DateTime.Now;

            var temp = new
            {
                Hour = (int)(end.TimeOfDay.TotalHours - now.TimeOfDay.TotalHours < 0 ? 0 : (end.TimeOfDay.TotalHours - now.TimeOfDay.TotalHours) % 24),
                Minute = (int)(end.TimeOfDay.TotalMinutes - now.TimeOfDay.TotalMinutes < 0 ? 0 : (end.TimeOfDay.TotalMinutes - now.TimeOfDay.TotalMinutes) % 60),
                Second = (int)(end.TimeOfDay.TotalSeconds - now.TimeOfDay.TotalSeconds < 0 ? 0 : (end.TimeOfDay.TotalSeconds - now.TimeOfDay.TotalSeconds) % 3600 % 60),
                Diff = end.TimeOfDay.TotalSeconds - now.TimeOfDay.TotalSeconds < 0 ? 0 : end.TimeOfDay.TotalSeconds - now.TimeOfDay.TotalSeconds
            };

            //ExamScheduleRegistrationDetail detail = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == memberId && x.ExamScheduleLocation.ExamScheduleId == detailId).FirstOrDefault();
            //TimeExtension te = timeExtensionRepository.Get(x => x.ExamScheduleRegistrationDetailId == detail.Id).LastOrDefault();
            //if (te == null)
            //{
            //    te = new TimeExtension();
            //    te.ExamScheduleRegistrationDetailId = detail.Id;
            //    te.ExtendTime = 0;
            //    te.LastAccess = DateTime.Now;
            //    te.LeftTime = new TimeSpan(0, 0, 0);

            //    timeExtensionRepository.Add(te);
            //}
            //else
            //{
            //    if (!te.LastAccess.HasValue)
            //        te.LastAccess = DateTime.Now;

            //    if (te.LastAccess.Value.TimeOfDay < detail.ExamScheduleLocation.ExamSchedule.GetRealEndTime(detail.ExamScheduleRegistration.MemberId))
            //    {
            //        TimeSpan timeSpan = (DateTime.Now.TimeOfDay > detail.ExamScheduleLocation.ExamSchedule.GetRealEndTime(detail.ExamScheduleRegistration.MemberId) ?
            //                        detail.ExamScheduleLocation.ExamSchedule.GetRealEndTime(detail.ExamScheduleRegistration.MemberId) : DateTime.Now.TimeOfDay).Subtract(te.LastAccess.Value.TimeOfDay);
            //        if (timeSpan > new TimeSpan(0, 0, 1))
            //            te.LeftTime = te.LeftTime.Value.Add(timeSpan);
            //    }
            //    te.LastAccess = DateTime.Now;

            //    timeExtensionRepository.Update(te);
            //}

            return ResponseJson("success", JsonSerialize(temp));
        }

        [AuthorizeUser(Type = "Member")]
        public async Task<ActionResult> Examination(int caseType = 0, int caseNumber = 0)
        {
            var member = (Member)Session[Key.USER];
            var endRangeDate = DateTime.Now.AddMinutes(15);
            TimeSpan time = DateTime.Now.TimeOfDay;
            short status = (short)ExamLogStatusDesc.EndExam;
            ExamScheduleRegistrationDetail examRegisDetail = null;

            var now = DateTime.Now.TimeOfDay;

            if (loginExamRepository.Get(x => x.MemberId == member.Id).Count() > 0 && Request.Cookies["AuthId"] == null)
            {
                return Redirect("/");
            }

            if (Session[Key.EXAM_REGISTRATION_DETAIL_ID] == null)
            {
                var examRegisDetails = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == member.Id
                                   && x.ExamScheduleLocation.ExamSchedule.ExamDate == endRangeDate.Date
                                   && x.ExamScheduleLocation.ExamSchedule.StartTime <= endRangeDate.TimeOfDay
                                   && x.ExamLogs.Where(y => y.StatusId == status).Count() <= 0)
                                   .Where(x => x.ExamScheduleLocation.ExamSchedule.GetRealEndTime(member.Id) >= now).ToList();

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
                    examRegisDetail.ExamScheduleLocation.ExamSchedule.GetRealEndTime(member.Id) < time)
                {
                    Session["IN EXAM"] = null;
                    Session["ALREADY EXAM"] = null;

                    string memberId = member.Id;
                    foreach (var item in (await loginExamRepository.GetAsync(x => x.MemberId == memberId)).ToList())
                    {
                        await loginExamRepository.DeleteAsync(item);
                    }
                    Response.Cookies["AuthId"].Expires = DateTime.Now.AddDays(-1);

                    return Redirect("/Exam/Detail");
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

                minutes += examRegisDetail.TimeExtensions.Count > 0 ? examRegisDetail.TimeExtensions.FirstOrDefault().ExtendTime : 0;

                data.end = examRegisDetail.ExamScheduleLocation.ExamSchedule.ExamDate.Add(
                    examRegisDetail.ExamScheduleLocation.ExamSchedule.StartTime.Add(new TimeSpan(0, minutes, 0)));

                data.cases = examRegisDetail.ExamCases.Count() <= 0 ? new List<ExamCase>() : examRegisDetail.ExamCases.ToList();

                if (Session["JUST ANSWERED"] != null)
                {
                    //ExamCase caseTemp = data.cases.Where(x => x.Id == Int32.Parse(Session["JUST ANSWERED"].ToString())).FirstOrDefault();
                    //caseType = data.cases.Where(x => x.Id == Int32.Parse(Session["JUST ANSWERED"].ToString())).FirstOrDefault().Case.CaseMakerDetail.CaseMaking.CaseTypeId;
                    //caseNumber = data.cases.Where(x => x.Case.CaseMakerDetail.CaseMaking.CaseTypeId == caseType).OrderBy(x => x.Id).ToList().FindIndex(x => x.Id == caseTemp.Id) + 2;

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
                    //if (data.cases.Where(x => x.Case.CaseMakerDetail.CaseMaking.CaseTypeId == caseType).Count() == caseNumber)
                    //{
                    //    if (data.cases.LastOrDefault().Case.CaseMakerDetail.CaseMaking.CaseTypeId != caseType)
                    //    {
                    //        data.Case = data.cases
                    //            .Where(x => x.Case.CaseMakerDetail.CaseMaking.CaseTypeId == caseType + 1)
                    //            .FirstOrDefault();
                    //    }
                    //    else
                    //    {
                    //        return RedirectToAction("Examination");
                    //    }
                    //}
                    //else
                    //{
                    //    data.Case = data.cases
                    //        .Where(x => x.Case.CaseMakerDetail.CaseMaking.CaseTypeId == caseType)
                    //        .ElementAt(caseNumber - 1);
                    //}
                }

                AddExamLog((short)ExamLogStatusDesc.Agreed, examRegisDetail.Id);

                AddExamLog((short)ExamLogStatusDesc.EnterExam, examRegisDetail.Id);
            }
            else
            {
                var logs = (await examLogRepository.GetAsync(x => x.ExamScheduleRegistrationDetailId == examRegisDetail.Id)).ToList();

                foreach (var item in logs)
                {
                    await examLogRepository.DeleteAsync(item);
                }

                return Redirect("/");
            }

            data.StudentAnswerNotChoice = await data.GetStudentAnswerAsync(data.Case.Id);

            data.StudentAnswerChoices = new List<AnswerChoice>();
            foreach (var item in data.Case.Case.CaseChoices.ToList())
            {
                data.StudentAnswerChoices.Add(new AnswerChoice
                {
                    ChoiceId = item.Id,
                    IsCorrect = await data.GetStudentAnswerAsync(item.Id, data.Case.Id)
                });
            }

            return View(data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Member")]
        public async Task<ActionResult> Examination(ExamPostViewModel data)
        {
            var member = (Member)Session[Key.USER];

            if (data.answers == null || data.answers.Count() <= 0)
                return ResponseJson("redirect", Url.Action("Examination"));

            ExamSchedule examSchedule = examCaseRepository.Find(data.answers.FirstOrDefault().Key).ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule;
            DateTime end = examSchedule.ExamDate.Date.Add(examSchedule.GetRealEndTime(member.Id));

            if (DateTime.Now > end.AddSeconds(30))
                return ResponseJson("redirect", Url.Action("Examination"));

            var answers = data.answers;
            var answerTime = DateTime.Now;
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
                if ((await examAnswerRepository.GetAsync(x => x.ExamCaseId == item.ExamCaseId && x.MemberId == item.MemberId)).Count() > 0)
                {
                    if ((item.Answer != null && item.Answer != "") || (item.AnswerChoiceId != null && item.AnswerChoiceId != 0))
                    {
                        ExamAnswer examAnswer = (await examAnswerRepository.GetAsync(x => x.ExamCaseId == item.ExamCaseId && x.MemberId == item.MemberId)).FirstOrDefault();
                        examAnswer.Answer = item.Answer;
                        examAnswer.AnswerChoiceId = item.AnswerChoiceId;
                        examAnswer.Time = item.Time;

                        await examAnswerRepository.UpdateAsync(examAnswer);
                    }
                }
                else
                {
                    if ((item.Answer != null && item.Answer != "") || (item.AnswerChoiceId != null && item.AnswerChoiceId != 0))
                        await examAnswerRepository.AddAsync(item);
                }
            }

            if (examAnswers.Count() > 0)
            {
                Session["JUST ANSWERED"] = examAnswers.FirstOrDefault().ExamCaseId;
            }

            ExamCase temp = examCaseRepository.Find(examAnswers.FirstOrDefault().ExamCaseId);
            int caseTypeId = temp.Case.CaseMakerDetail.CaseMaking.CaseTypeId;

            int num = temp.ExamScheduleRegistrationDetail.ExamCases.Where(x => x.Case.CaseMakerDetail.CaseMaking.CaseTypeId == caseTypeId).OrderBy(x => x.Id).ToList().FindIndex(x => x.Id == temp.Id) + 1;

            if (temp.ExamScheduleRegistrationDetail.ExamCases.Where(x => x.Case.CaseMakerDetail.CaseMaking.CaseTypeId == caseTypeId).Count() == num)
            {
                if (temp.ExamScheduleRegistrationDetail.ExamCases.LastOrDefault().Case.CaseMakerDetail.CaseMaking.CaseTypeId != caseTypeId)
                {
                    caseTypeId = temp.ExamScheduleRegistrationDetail.ExamCases.Select(x => x.Case.CaseMakerDetail.CaseMaking.CaseTypeId).Distinct().Where(x => x > caseTypeId).FirstOrDefault();
                    num = 1;
                }
                else
                {
                    return ResponseJson("redirect", Url.Action("Examination"));
                }
            }
            else
            {
                num += 1;
            }

            return ResponseJson("redirect", Url.Action("Examination") + "?caseType=" + caseTypeId + "&caseNumber=" + num);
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
            ExamCase tempExamCase = examCaseRepository.Get(x => x.ExamScheduleRegistrationDetailId == examScheduleRegistrationDetail.Id).FirstOrDefault();
            CaseSetting caseSetting = caseSettingRepository.Get(x => x.CourseId == courseId).Where(x =>
                (x.ValidTo != null && tempExamCase != null && x.ValidTo > tempExamCase.GeneratedAt) || x.ValidTo == null)
            .OrderBy(x => x.Id).FirstOrDefault();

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

        [AuthorizeUser(Type = "Member")]
        public ActionResult GetFinishData()
        {
            Dictionary<string, KeyValuePair<int, int>> data = new Dictionary<string, KeyValuePair<int, int>>();

            int id = Session[Key.EXAM_REGISTRATION_DETAIL_ID] == null ? -1 : (int)Session[Key.EXAM_REGISTRATION_DETAIL_ID];

            ExamScheduleRegistrationDetail examScheduleRegistrationDetail = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.Id == id).FirstOrDefault();

            if (examScheduleRegistrationDetail == null)
            {
                return ResponseJson("redirect", Url.Action("Intro", "Exam"));
            }

            int courseId = examScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.CourseId;
            ExamCase tempExamCase = examCaseRepository.Get(x => x.ExamScheduleRegistrationDetailId == examScheduleRegistrationDetail.Id).FirstOrDefault();
            CaseSetting caseSetting = caseSettingRepository.Get(x => x.CourseId == courseId).Where(x =>
                (x.ValidTo != null && tempExamCase != null && x.ValidTo > tempExamCase.GeneratedAt) || x.ValidTo == null)
            .OrderBy(x => x.Id).FirstOrDefault();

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

            return ResponseJson("success", JsonSerialize(data));
        }

        [AuthorizeUser(Type = "Member")]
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
        [ValidateAntiForgeryToken]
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