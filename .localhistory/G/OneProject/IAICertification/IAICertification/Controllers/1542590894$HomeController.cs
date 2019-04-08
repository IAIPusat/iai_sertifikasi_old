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

        public HomeController()
        {
            paymentWebService = PaymentWebService.GetInstance();
            caseMakingRepository = CaseMakingRepository.GetInstance();
            examCorrectorRepository = ExamCorrectorRepository.GetInstance();
            examReportRepository = ExamReportRepository.GetInstance();
            examScheduleRegistrationRepository = ExamScheduleRegistrationRepository.GetInstance();
            examScheduleRepository = ExamScheduleRepository.GetInstance();
            loginExamRepository = LoginExamRepository.GetInstance();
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
        public ActionResult Member()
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
                    esrd.ExamScheduleLocation.ExamSchedule.EndTime >= timeOfDay && 
                    esrd.ExamLogs.Where(y => y.StatusId == status).Count() <= 0
                ).ToList();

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
                    Session["ALREADY EXAM"] = "Already Exam";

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

                foreach (var item in loginExamRepository.Get(x => x.MemberId == memberId).ToList())
                {
                    loginExamRepository.Delete(item);
                }
                Response.Cookies["AuthId"].Expires = DateTime.Now.AddDays(-1);
            }
            
            DateTime now = DateTime.Now.Date;

            MemberViewModel data = new MemberViewModel
            {
                RegisteredExamSchedule = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == member.Id &&
                                            x.ExamScheduleLocation.ExamSchedule.ExamDate >= now &&
                                            x.ExamScheduleVerifications.Count() > 0 &&
                                            x.ExamScheduleVerifications.OrderByDescending(y => y.Date).FirstOrDefault().Approved == 1)
                                            .Select(x => x.ExamScheduleLocation)
                                            .ToList(),
                AvailableExamSchedule = examScheduleRepository.GetLocations(x => x.ExamSchedule.ExamDate > now).ToList(),
                Request = Request
            };

            return View(data);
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
        public ActionResult Remove(string code, string name)
        {
            string status = paymentWebService.DeletePayment(Request, code, name).ToString();
            return Content(status);
        }
    }
}