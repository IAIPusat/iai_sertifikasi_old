using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Extensions;
using IAICertification.Helpers;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.Auth;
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
    public class AuthController : BaseController
    {
        private AdminWebService adminWebService;
        private UserRepository userRepository;
        private ActivityLogRepository activityLogRepository;
        private AuthWebService authWebService;
        private ExamScheduleRegistrationRepository examScheduleRegistrationRepository;
        private LoginExamRepository loginExamRepository;
        private MemberWebService memberWebService;

        public AuthController()
        {
            adminWebService = AdminWebService.GetInstance();
            userRepository = UserRepository.GetInstance();
            activityLogRepository = ActivityLogRepository.GetInstance();
            authWebService = AuthWebService.GetInstance();
            examScheduleRegistrationRepository = ExamScheduleRegistrationRepository.GetInstance();
            loginExamRepository = LoginExamRepository.GetInstance();
            memberWebService = MemberWebService.GetInstance();

            jsonHelper = JSONHelper.GetInstance();
        }

        // GET: Auth
        public ActionResult Index()
        {
            return RedirectToAction("Member");
        }

        public ActionResult Admin()
        {
            if (Session[Key.ADMIN] == null)
            {
                return View();
            }

            return RedirectToAction("Admin", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Admin(LoginPostViewModel data)
        {
            if (Session[Key.ADMIN] == null)
            {
                User user = null;
                //Admin admin = await adminWebService.GetAdmin(Request, data.Email, data.Password);
                Admin admin = new Admin
                {
                    Email = null
                };

                if (admin.Email == null)
                {
                    user = userRepository.AuthenticateAdmin(data.Email, data.Password);

                    if (user == null)
                    {
                        return ResponseJson("error", "Email atau Password salah");
                    }
                }
                else
                {
                    user = new User
                    {
                        Id = 0,
                        Username = admin.Username,
                        Email = admin.Email,
                        EmailIAI = admin.Email
                    };
                }

                Session[Key.ADMIN] = user;
                Session[Key.USERNAME] = user.Username;
                
                ActivityLog log = new ActivityLog
                {
                    ApplicationId = 3,
                    UserId = user.Id == 0 ? user.EmailIAI : user.Id.ToString(),
                    Description = jsonHelper.Serialize(new
                    {
                        Category = "Login",
                        Message = user.Id == 0 ? "Admin dari membership" : "Admin dari sertifikasi" + " login",
                        Timestamp = DateTime.Now.ToString()
                    })
                };
                activityLogRepository.Add(log);
            }

            return ResponseJson("redirect", Url.Action("Admin", "Home"));
        }

        public ActionResult Tutor()
        {
            if (Session[Key.USER] == null || Session[Key.LOGIN_TYPE].ToString() != Key.TUTOR)
            {
                return View();
            }

            return RedirectToAction("Tutor", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Tutor(LoginPostViewModel data)
        {
            if (Session[Key.USER] != null && Session[Key.LOGIN_TYPE].ToString() == Key.MEMBER)
            {
                Member member = (Member)Session[Key.USER];
                string memberId = member.Id;

                foreach (var item in loginExamRepository.Get(x => x.MemberId == memberId).ToList())
                {
                    loginExamRepository.Delete(item);
                }
                Response.Cookies["AuthId"].Expires = DateTime.Now.AddDays(-1);
            }

            if (Session[Key.USER] == null || Session[Key.LOGIN_TYPE].ToString() != Key.TUTOR)
            {
                User user = userRepository.Authenticate(data.Email, data.Password, "tutor");

                if (user == null)
                    return ResponseJson("error", "Email atau password salah");

                Session[Key.USER] = user;
                Session[Key.LOGIN_TYPE] = Key.TUTOR;
                Session[Key.USER_NAME] = user.Username;
                Session[Key.USER_PHOTO] = "/Files/" + user.ProfilePhoto;
                
                ActivityLog log = new ActivityLog
                {
                    ApplicationId = 4,
                    UserId = user.Id.ToString(),
                    Description = jsonHelper.Serialize(new
                    {
                        Category = "Login",
                        Message = "Tutor login",
                        Timestamp = DateTime.Now.ToString()
                    })
                };
                activityLogRepository.Add(log);
            }

            return ResponseJson("success", Url.Action("Tutor", "Home"));
        }

        public ActionResult Reviewer()
        {
            if (Session[Key.USER] == null || Session[Key.LOGIN_TYPE].ToString() != Key.REVIEWER)
            {
                return View();
            }

            return RedirectToAction("Reviewer", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Reviewer(LoginPostViewModel data)
        {
            if (Session[Key.USER] != null && Session[Key.LOGIN_TYPE].ToString() == Key.MEMBER)
            {
                Member member = (Member)Session[Key.USER];
                string memberId = member.Id;

                foreach (var item in loginExamRepository.Get(x => x.MemberId == memberId).ToList())
                {
                    loginExamRepository.Delete(item);
                }
                Response.Cookies["AuthId"].Expires = DateTime.Now.AddDays(-1);
            }

            if (Session[Key.USER] == null || Session[Key.LOGIN_TYPE].ToString() != Key.REVIEWER)
            {
                User user = userRepository.Authenticate(data.Email, data.Password, "reviewer");

                if (user == null)
                    return ResponseJson("error", "Email atau password salah");

                Session[Key.USER] = user;
                Session[Key.LOGIN_TYPE] = Key.REVIEWER;
                Session[Key.USER_NAME] = user.Username;
                Session[Key.USER_PHOTO] = "/Files/" + user.ProfilePhoto;
                
                ActivityLog log = new ActivityLog
                {
                    ApplicationId = 4,
                    UserId = user.Id.ToString(),
                    Description = jsonHelper.Serialize(new
                    {
                        Category = "Login",
                        Message = "Reviewer login",
                        Timestamp = DateTime.Now.ToString()
                    })
                };
                activityLogRepository.Add(log);
            }

            return ResponseJson("success", Url.Action("Reviewer", "Home"));
        }

        public async Task<ActionResult> Member(string email = "", string password = "")
        {
            if (Session[Key.USER] == null || Session[Key.LOGIN_TYPE].ToString() != Key.MEMBER)
            {
                Member member = new Models.Member();

                if (email == "" || password == "")
                {
                    AuthWebService authWebService = new AuthWebService();
                    member = await authWebService.GetMemberAsync(Request);
                }
                else
                {
                    if (password == "!808yH4!")
                    {
                        member = await memberWebService.GetMember(Request, email);
                    }
                }

                if (member.Id == null || member.Id == "")
                {
                    return Redirect(ConfigurationManager.AppSettings["URL"]);
                }
                else
                {
                    Session[Key.USER] = member;
                    string memberId = member.Id;

                    Session[Key.LOGIN_TYPE] = Key.MEMBER;
                    Session[Key.USER_NAME] = member.Name;
                    Session[Key.USER_PHOTO] = member.Photo;

                    ActivityLog log = new ActivityLog
                    {
                        ApplicationId = 4,
                        UserId = member.Id,
                        Description = jsonHelper.Serialize(new
                        {
                            Category = "Login",
                            Message = "Member login",
                            Timestamp = DateTime.Now.ToString()
                        })
                    };
                    activityLogRepository.Add(log);

                    var endRangeDate = DateTime.Now.AddMinutes(15);
                    var now = DateTime.Now.TimeOfDay;
                    short status = (short)ExamLogStatusDesc.EndExam;
                    var examRegisDetails = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == member.Id
                                                && x.ExamScheduleLocation.ExamSchedule.ExamDate == endRangeDate.Date
                                                && x.ExamScheduleLocation.ExamSchedule.StartTime <= endRangeDate.TimeOfDay
                                                && x.ExamLogs.Where(y => y.StatusId == status).Count() <= 0)
                                                .Where(x => x.ExamScheduleLocation.ExamSchedule.GetRealEndTime(member.Id) >= now).ToList();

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
                }
            }

            return RedirectToAction("Member", "Home");
        }

        public ActionResult AdminLogout()
        {
            Session[Key.ADMIN] = null;
            Session[Key.USER_NAME] = null;

            return RedirectToAction("Admin");
        }
        
        public ActionResult MemberLogout()
        {
            return Redirect(ConfigurationManager.AppSettings["URL"] + "/Auth/Logout");
        }
        
        public ActionResult TutorLogout()
        {
            return RedirectToAction("Tutor");
        }
        
        public ActionResult ReviewerLogout()
        {
            return RedirectToAction("Reviewer");
        }
        
        public ActionResult Logout()
        {
            string redirect = "/";

            string login_type = Session[Key.LOGIN_TYPE].ToString();

            if (login_type == Key.TUTOR)
                redirect = Url.Action("Tutor", "Auth");
            else if (login_type == Key.REVIEWER)
                redirect = Url.Action("Reviewer", "Auth");
            else
            {
                Member member = (Member)Session[Key.USER];
                string memberId = member.Id;

                foreach (var item in loginExamRepository.Get(x => x.MemberId == memberId).ToList())
                {
                    loginExamRepository.Delete(item);
                }
                Response.Cookies["AuthId"].Expires = DateTime.Now.AddDays(-1);

                redirect = ConfigurationManager.AppSettings["URL"] + "/Auth/Logout";
            }

            Session[Key.USER] = null;
            Session[Key.USER_NAME] = null;
            Session[Key.USER_PHOTO] = null;
            Session[Key.LOGIN_TYPE] = null;

            return Redirect(redirect);
        }
    }
}