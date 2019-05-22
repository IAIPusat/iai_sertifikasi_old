using CrystalDecisions.CrystalReports.Engine;
using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Extensions;
using IAICertification.Helpers;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.ExamScore;
using IAICertification.WebServices;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using static IAICertification.Extensions.Enums;

namespace IAICertification.Controllers
{
    public class ExamScoreController : BaseController
    {
        private CertificationRepository certificationRepository;
        private CaseTypeRepository caseTypeRepository;
        private CaseSettingRepository caseSettingRepository;
        private ExamCaseRepository examCaseRepository;
        private CourseRepository courseRepository;
        private YudisiumRepository yudisiumRepository;
        private ExamScheduleRepository examScheduleRepository;
        private ExamCorrectorRepository examCorrectorRepository;
        private UserRepository userRepository;
        private ExamScoreRepository examScoreRepository;
        private MemberWebService memberWebService;
        private NotificationRepository notificationRepository;
        private EmailRepository emailRepository;
        private ExamScheduleRegistrationRepository examScheduleRegistrationRepository;
        private ExamAnswerRepository examAnswerRepository;
        private ExamResultRepository examResultRepository;

        public ExamScoreController()
        {
            certificationRepository = CertificationRepository.GetInstance();
            caseTypeRepository = CaseTypeRepository.GetInstance();
            caseSettingRepository = CaseSettingRepository.GetInstance();
            examCaseRepository = ExamCaseRepository.GetInstance();
            courseRepository = CourseRepository.GetInstance();
            yudisiumRepository = YudisiumRepository.GetInstance();
            examScheduleRepository = ExamScheduleRepository.GetInstance();
            examCorrectorRepository = ExamCorrectorRepository.GetInstance();
            userRepository = UserRepository.GetInstance();
            examScoreRepository = ExamScoreRepository.GetInstance();
            memberWebService = MemberWebService.GetInstance();
            notificationRepository = NotificationRepository.GetInstance();
            emailRepository = EmailRepository.GetInstance();
            examScheduleRegistrationRepository = ExamScheduleRegistrationRepository.GetInstance();
            examAnswerRepository = ExamAnswerRepository.GetInstance();
            examResultRepository = ExamResultRepository.GetInstance();
        }

        [AuthorizeUser(Type = "Tutor|Member")]
        public User CurrUser()
        {
            return (User)Session[Key.USER];
        }

        [AuthorizeUser(Type = "Member")]
        public FileResult DownloadCertificate(int cId)
        {
            Member member = (Member)Session[Key.USER];

            Certification c = certificationRepository.Find(cId);

            string reportName = c.CertificateTemplate;
            string memberId = CurrUser().EmailIAI;

            //var x = Path.Combine(Server.MapPath("~/Certificates"), reportName);

            ReportDocument reportDocument = new ReportDocument();
            reportDocument.Load(Path.Combine(Server.MapPath("~/Certificates"), reportName));

            List<Certification> certifications = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == memberId)
                .Select(x => x.ExamScheduleLocation.ExamSchedule.Course.Certification).ToList();

            Dictionary<Certification, DateTime> result = new Dictionary<Certification, DateTime>();

            foreach (var item in certifications)
            {
                int flag = 0;

                foreach (var item2 in certifications.SelectMany(x => x.Courses).ToList())
                {
                    List<Yudisium> yudisiums = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == memberId &&
                            x.ExamScheduleLocation.ExamSchedule.CourseId == item2.Id).ToList().Where(x => IsPass(x.ExamScheduleLocation.ExamScheduleId, memberId))
                            .Where(x => x.Yudisiums.OrderByDescending(y => y.Date).Where(y => y.Approved == 1).Count() > 0)
                            .SelectMany(x => x.Yudisiums)
                            .OrderByDescending(x => x.Date)
                            .ToList();

                    if (yudisiums.Count() <= 0)
                    {
                        flag = 1;
                    }
                }

                if (flag == 0)
                {
                    Yudisium yudisium = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == memberId &&
                               x.ExamScheduleLocation.ExamSchedule.Course.CertificationId == item.Id).SelectMany(x => x.Yudisiums)
                               .OrderByDescending(x => x.Date).FirstOrDefault();
                    result.Add(item, yudisium.Date);
                }
            }

            var res = result.Select(x => new
            {
                KodeSertifikasi = x.Key.Code,
                NamaSertifikasi = x.Key.Name,
                LogoSertifikasi = x.Key.Image,
                MasaBerlakuSertifikasi = x.Key.Duration,
                DeskripsiSertifikasi = x.Key.Description,
                JumlahSubjekUjianSertifikasi = x.Key.Courses.Count(),
                NamaPeserta = member.Name,
                FotoPeserta = member.Photo,
                EmailPeserta = member.Email,
                EmailIAIPeserta = member.EmailIAI,
                JenisKelaminPeserta = member.Gender,
                TempatLahirPeserta = member.BirthPlace,
                TanggalLahirPeserta = member.BirthDate.Day,
                TanggalLahirPesertaTextIndo = NumberHelper.ToText(member.BirthDate.Day),
                TanggalLahirPesertaTextEng = NumberHelper.ToDateWordsEng(member.BirthDate.Day),
                BulanLahirPeserta = member.BirthDate.Month,
                BulanLahirPesertTextIndo = NumberHelper.ToMonth(member.BirthDate.Month),
                BulanLahirPesertaTextEng = NumberHelper.ToMonthEng(member.BirthDate.Month),
                TahunLahirPeserta = member.BirthDate.Year,
                TahunLahirPesertaTextIndo = NumberHelper.ToText(member.BirthDate.Year),
                TahunLahirPesertaTextEng = NumberHelper.ToTextEng(member.BirthDate.Year),
                NoKTPPeserta = member.IDCardNumber,
                TanggalLulus = x.Value.Day,
                TanggalLulusTextIndo = NumberHelper.ToText(x.Value.Day),
                TanggalLulusTextEng = NumberHelper.ToDateWordsEng(x.Value.Day),
                BulanLulus = x.Value.Month,
                BulanLulusTextIndo = NumberHelper.ToMonth(x.Value.Month),
                BulanLulusTextEng = NumberHelper.ToMonthEng(x.Value.Month),
                TahunLulus = x.Value.Year,
                TahunLulusTextIndo = NumberHelper.ToText(x.Value.Year),
                TahunLulusTextEng = NumberHelper.ToTextEng(x.Value.Year)
            }).ToList();

            // UPDATE DULU
            //List<object> res = new List<object>();
            //res.Add(new
            //{
            //    IdSertifikasi = "1",
            //    NamaSertifikasi = "CAFB",
            //    TanggalLulus = DateTime.Now.Date,
            //    NamaPeserta = "Boby Hartanto",
            //    FotoPeserta = "http://sertifikasi.iaiglobal.or.id/Files/b5bfde4e-6478-4b28-9d44-2fa0c22b33d3.jpg"
            //});

            reportDocument.SetDataSource(res);
            //CrystalReportViewer crystalReportViewer = new CrystalReportViewer();
            //crystalReportViewer.CssFilename = Path.Combine(Server.MapPath("~/Certificates"), "default.css");
            //crystalReportViewer.ReportSource = reportDocument;
            //crystalReportViewer.DataBind();
            //crystalReportViewer.RefreshReport();

            Response.Buffer = false;
            Response.ClearContent();
            Response.ClearHeaders();

            Stream stream = reportDocument.ExportToStream(CrystalDecisions.Shared.ExportFormatType.PortableDocFormat);
            stream.Seek(0, SeekOrigin.Begin);

            return File(stream, "application/pdf", reportName.Replace(".rpt", ".pdf"));
        }

        [AuthorizeUser(Type = "Admin")]
        public User CurrAdmin()
        {
            return (User)Session[Key.ADMIN];
        }

        [AuthorizeUser(Type = "Tutor")]
        public async Task<ActionResult> Create()
        {
            var USERID = CurrUser().Id;

            int.TryParse(Request.QueryString["id"], out int examRegisId);

            if (examRegisId == 0)
                return RedirectToAction("Detail", "Marking");

            ExamScheduleRegistrationDetail detail = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.Id == examRegisId).FirstOrDefault();

            if (detail == null)
                return RedirectToAction("Detail", "Marking");

            Member member = await memberWebService.GetMember(Request, detail.ExamScheduleRegistration.MemberId);

            CreateViewModel model = new CreateViewModel();
            model.EssayScores = new Dictionary<int, int>();
            model.CasesScores = new Dictionary<int, int>();

            List<ExamAnswer> essayAnswers = new List<ExamAnswer>();
            List<ExamCase> essayCase = detail.ExamCases.Where(x => x.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "isian").ToList();
            foreach (var c in essayCase)
            {
                //search user answer
                ExamAnswer ans = examAnswerRepository.Get(x => x.ExamCaseId == c.Id && x.MemberId == member.Id).FirstOrDefault();
                if (ans != null)
                {
                    essayAnswers.Add(ans);
                }
                model.EssayScores.Add(c.Id, examScoreRepository.Get(x => x.ExamCaseId == c.Id && x.MemberId == member.Id && x.CorrectorId == USERID).Count() <= 0 ? 0 :
                    examScoreRepository.Get(x => x.ExamCaseId == c.Id && x.MemberId == member.Id && x.CorrectorId == USERID).FirstOrDefault().Score);
            }

            List<ExamAnswer> casesAnswers = new List<ExamAnswer>();
            List<ExamCase> casesCase = detail.ExamCases.Where(x => x.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "kasus").ToList();
            foreach (var c in casesCase)
            {
                //search user answer
                ExamAnswer ans = examAnswerRepository.Get(x => x.ExamCaseId == c.Id && x.MemberId == member.Id).FirstOrDefault();
                if (ans != null)
                {
                    casesAnswers.Add(ans);
                }
                model.CasesScores.Add(c.Id, examScoreRepository.Get(x => x.ExamCaseId == c.Id && x.MemberId == member.Id && x.CorrectorId == USERID).Count() <= 0 ? 0 :
                    examScoreRepository.Get(x => x.ExamCaseId == c.Id && x.MemberId == member.Id && x.CorrectorId == USERID).FirstOrDefault().Score);
            }

            model.ExamScheduleRegistrationId = examRegisId;
            model.MemberId = member.MemberId;
            model.MemberName = member.Name;
            model.EssayCases = essayCase;
            model.EssayAnswers = essayAnswers;
            model.CasesCases = casesCase;
            model.CasesAnswers = casesAnswers;

            model.USERID = USERID;

            return View(model);
        }

        [AuthorizeUser(Type = "Member")]
        public ActionResult Detail()
        {
            string memberId = CurrUser().EmailIAI;

            List<ExamScheduleRegistrationDetail> registrations = examScheduleRegistrationRepository.GetRegistrationDetails(x =>
                (x.ExamScheduleRegistration.MemberId == memberId)
            ).Distinct()
            .ToList();

            DetailViewModel data = new DetailViewModel
            {
                Certifications = registrations.Select(x => x.ExamScheduleLocation.ExamSchedule.Course.Certification).Distinct().ToList(),
                CertificationMembers = registrations.SelectMany(x => x.ExamScheduleLocation.ExamSchedule.Course.Certification.CertificationMembers.Where(y => y.MemberId == memberId).Distinct()).Distinct().ToList(),
                Periods = registrations.Select(x => x.ExamScheduleLocation.ExamSchedule.Period).Distinct().ToList(),
                MemberId = CurrUser().EmailIAI,
            };

            if (Session[Key.DETAIL_EXAM_RESULT] != null)
            {
                data.ExamScheduleRegistrationDetails = (List<ExamScheduleRegistrationDetail>)Session[Key.DETAIL_EXAM_RESULT];

                DetailPostViewModel t = (DetailPostViewModel)Session[Key.DETAIL_EXAM_RESULT_SEARCH];
                TempData["CertificationId"] = t.CertificationId;
                TempData["ExamMemberId"] = t.ExamMemberId;
                TempData["PeriodId"] = t.PeriodId;

                Session[Key.DETAIL_EXAM_RESULT] = Session[Key.DETAIL_EXAM_RESULT_SEARCH] = null;
            }

            return View(data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Member")]
        public ActionResult Detail(DetailPostViewModel temp)
        {
            string memberId = CurrUser().EmailIAI;

            Session[Key.DETAIL_EXAM_RESULT_SEARCH] = temp;

            Session[Key.DETAIL_EXAM_RESULT] = examScheduleRegistrationRepository.GetRegistrationDetails(x =>
                (x.ExamScheduleRegistration.MemberId == memberId) &&
                (temp.CertificationId == 0 ? true : x.ExamScheduleLocation.ExamSchedule.Course.CertificationId == temp.CertificationId) &&
                (temp.PeriodId == 0 ? true : x.ExamScheduleLocation.ExamSchedule.PeriodId == temp.PeriodId) &&
                (x.Yudisiums.OrderByDescending(y => y.Date).FirstOrDefault().Approved == 1)
            )
            .Where(x => (temp.ExamMemberId == null ? true : x.ExamScheduleLocation.ExamSchedule.Course.Certification.CertificationMembers
                            .Where(y => x.ExamScheduleRegistration.Date >= y.Date
                                && x.ExamScheduleRegistration.Date <= y.Date.AddYears(y.Certification.Duration)
                                && y.ExamMemberId == temp.ExamMemberId).Count() > 0))
            .ToList();

            return ResponseJson("redirect", Url.Action("Detail"));
        }

        [AuthorizeUser(Type = "Member")]
        public ActionResult GetExamScoreSpecification(DetailPostViewModel temp)
        {
            string memberId = CurrUser().EmailIAI;

            List<ExamScheduleRegistrationDetail> registrations_1 = examScheduleRegistrationRepository.GetRegistrationDetails(x =>
                (x.ExamScheduleRegistration.MemberId == memberId)
            ).Distinct()
            .ToList();

            List<ExamScheduleRegistrationDetail> registrations_2 = registrations_1.Where(x =>
                (temp.CertificationId == 0 ? true : x.ExamScheduleLocation.ExamSchedule.Course.CertificationId == temp.CertificationId) &&
                (temp.ExamMemberId == "0" ? true : x.ExamScheduleLocation.ExamSchedule.Course.Certification.CertificationMembers
                    .Where(y => x.ExamScheduleRegistration.Date >= y.Date
                            && x.ExamScheduleRegistration.Date <= y.Date.AddYears(y.Certification.Duration)
                            && y.ExamMemberId == temp.ExamMemberId).Count() > 0) &&
                (temp.PeriodId == 0 ? true : x.ExamScheduleLocation.ExamSchedule.PeriodId == temp.PeriodId)
            ).Distinct()
            .ToList();

            DetailViewModel data = new DetailViewModel
            {
                Certifications = registrations_1.Select(x => x.ExamScheduleLocation.ExamSchedule.Course.Certification).Distinct()
                    .Select(x => new Certification
                    {
                        Id = x.Id,
                        Name = x.Name
                    }).ToList(),
                CertificationMembers = registrations_2.SelectMany(x => x.ExamScheduleLocation.ExamSchedule.Course.Certification.CertificationMembers
                    .Where(y => y.MemberId == memberId
                        && x.ExamScheduleRegistration.Date >= y.Date
                        && x.ExamScheduleRegistration.Date <= y.Date.AddYears(y.Certification.Duration)
                    ).Distinct()).Distinct()
                    .Select(x => new CertificationMember
                    {
                        ExamMemberId = x.ExamMemberId
                    }).ToList(),
                Periods = registrations_2.Select(x => x.ExamScheduleLocation.ExamSchedule.Period).Distinct()
                    .Select(x => new Period
                    {
                        Id = x.Id,
                        Name = x.Name
                    }).ToList()
            };

            return ResponseJson("data", JsonSerialize(data));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Tutor")]
        public async Task<ActionResult> Create(CreateViewModel data)
        {
            var USERID = CurrUser().Id;

            if (data.ExamScheduleRegistrationId == 0)
            {
                return ResponseJson("error", "Ujian tidak ditemukan");
            }

            ExamScheduleRegistrationDetail detail = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.Id == data.ExamScheduleRegistrationId).FirstOrDefault();

            if (detail == null)
            {
                return ResponseJson("error", "Ujian tidak ditemukan");
            }

            Member member = await memberWebService.GetMember(Request, detail.ExamScheduleRegistration.MemberId);

            IDictionary<int, int> essayScores = data.EssayScores;
            IDictionary<int, int> casesScores = data.CasesScores;

            if (essayScores != null)
            {
                foreach (var score in essayScores)
                {
                    ExamCase c = examCaseRepository.Get(x => x.Id == score.Key).FirstOrDefault();
                    if (c == null)
                    {
                        return ResponseJson("error", "Soal ujian tidak ditemukan");
                    }

                    int examcaseid = c.Id;
                    string memberid = member.Id;
                    if (examScoreRepository.Get(x => x.ExamCaseId == examcaseid && x.MemberId == memberid && x.CorrectorId == USERID).Count() > 0)
                    {
                        ExamScore temp = examScoreRepository.Get(x => x.ExamCaseId == examcaseid && x.MemberId == memberid && x.CorrectorId == USERID).FirstOrDefault();
                        temp.Score = score.Value < 0 ? 0 : score.Value;
                        examScoreRepository.Update(temp);
                    }
                    else
                    {
                        ExamScore newScore = new ExamScore();
                        newScore.ExamCaseId = c.Id;
                        newScore.Score = score.Value < 0 ? 0 : score.Value;
                        newScore.MemberId = member.Id;
                        newScore.CorrectorId = USERID;
                        newScore.Date = DateTime.Now;

                        examScoreRepository.Add(newScore);
                    }
                }
            }

            if (casesScores != null)
            {
                foreach (var score in casesScores)
                {
                    ExamCase c = examCaseRepository.Get(x => x.Id == score.Key).FirstOrDefault();
                    if (c == null)
                    {
                        return ResponseJson("error", "Soal ujian tidak ditemukan");
                    }

                    int examcaseid = c.Id;
                    string memberid = member.Id;
                    if (examScoreRepository.Get(x => x.ExamCaseId == examcaseid && x.MemberId == memberid && x.CorrectorId == USERID).Count() > 0)
                    {
                        ExamScore temp = examScoreRepository.Get(x => x.ExamCaseId == examcaseid && x.MemberId == memberid && x.CorrectorId == USERID).FirstOrDefault();
                        temp.Score = score.Value < 0 ? 0 : score.Value;
                        examScoreRepository.Update(temp);
                    }
                    else
                    {
                        ExamScore newScore = new ExamScore();
                        newScore.ExamCaseId = c.Id;
                        newScore.Score = score.Value < 0 ? 0 : score.Value;
                        newScore.MemberId = member.Id;
                        newScore.CorrectorId = USERID;
                        newScore.Date = DateTime.Now;

                        examScoreRepository.Add(newScore);
                    }
                }
            }

            return ResponseJson("successAndRedirect", "Nilai berhasil disimpan", Url.Action("Detail", "Marking"));
        }

        [AuthorizeUser(Type = "Admin")]
        public async Task<ActionResult> Yudisium()
        {
            YudisiumViewModel data = new YudisiumViewModel
            {
                Certifications = certificationRepository.Get(),
                Request = Request,
                Statuses = new Dictionary<int, String>()
                            {
                                { (int)ApprovalStatus.Diterima, ApprovalStatus.Diterima.ToString() },
                                { (int)ApprovalStatus.Ditolak, ApprovalStatus.Ditolak.ToString() },
                                { (int)ApprovalStatus.Belum_Diverifikasi, ApprovalStatus.Belum_Diverifikasi.ToString().Replace("_", " ") }
                }
            };

            if (Session[Key.YUDISIUM] != null)
            {
                data.ExamScheduleRegistrationDetails = (List<ExamScheduleRegistrationDetail>)Session[Key.YUDISIUM];

                SearchYudisiumViewModel t = (SearchYudisiumViewModel)Session[Key.YUDISIUM_SEARCH];
                TempData["Certification"] = t.CertificationId;
                TempData["Status"] = t.StatusId;

                Session[Key.YUDISIUM] = null;
                Session[Key.YUDISIUM_SEARCH] = null;

                data.Members = new List<Member>();
                foreach (var item in data.ExamScheduleRegistrationDetails.ToList())
                {
                    data.Members.Add(await data.GetMemberIn(item.ExamScheduleRegistration.MemberId));
                }
            }

            return View(data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Yudisium(YudisiumPostViewModel temp)
        {
            Yudisium y = new Yudisium
            {
                Approved = temp.Status,
                Date = DateTime.Now,
                UserId = CurrAdmin().Id
            };

            foreach (var item in temp.Ids.Where(x => x.Value))
            {
                ExamScheduleRegistrationDetail c = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.Id == item.Key).FirstOrDefault();
                y.ExamScheduleRegistrationDetails.Add(c);

                CaseSetting caseSetting = caseSettingRepository.Get(x => x.CourseId == c.ExamScheduleLocation.ExamSchedule.CourseId).OrderBy(x => x.Id).LastOrDefault();
                if (caseSetting != null)
                {
                    caseSetting.UsedUntil = DateTime.Now;
                    caseSettingRepository.Update(caseSetting);
                }
            }

            yudisiumRepository.Add(y);

            if (y.Approved == 1)
            {
                Email e = emailRepository.Find(1010).Clone();
                string content_ori = e.Content;
                string content = e.Content;

                foreach (var item in y.ExamScheduleRegistrationDetails.ToList())
                {
                    content = content_ori;

                    content = content.Replace("{SERTIFIKASI}", item.ExamScheduleLocation.ExamSchedule.Course.Certification.Name.ToLower());
                    content = content.Replace("{SUBJEKUJIAN}", item.ExamScheduleLocation.ExamSchedule.Course.Name.ToLower());

                    Notification n = new Notification
                    {
                        From = CurrAdmin().Id == 0 ? CurrAdmin().EmailIAI : CurrAdmin().Id.ToString(),
                        To = item.ExamScheduleRegistration.MemberId.ToString(),
                        Subject = "Hasil Ujian",
                        SendOn = DateTime.Now,
                        Content = content,
                    };
                    notificationRepository.Add(n);

                    e.Content = content;

                    SendEmail(item.ExamScheduleRegistration.MemberId.ToString(), e);
                }
            }

            return ResponseJson("successAndRedirect", "Yudisium hasil ujian telah disimpan", Url.Action("Yudisium"));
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
        [AuthorizeUser(Type = "Admin")]
        public ActionResult SearchYudisium(SearchYudisiumViewModel temp)
        {
            Session[Key.YUDISIUM_SEARCH] = temp;

            Session[Key.YUDISIUM] = examScheduleRegistrationRepository.GetRegistrationDetails(x =>
                (temp.CertificationId == 0 ? true : x.ExamScheduleLocation.ExamSchedule.Course.CertificationId == temp.CertificationId) &&
                (temp.StatusId == 0 ? true : 
                    (temp.StatusId == 3 ? x.Yudisiums.Count() == 0 : 
                        (x.Yudisiums.Count() > 0 && x.Yudisiums.Where(z => z.Approved == temp.StatusId).Count() > 0))) &&
                (x.ExamResultVerificationDetails.Count() > 0 && x.ExamResultVerificationDetails.Select(y => y.ExamResultVerification).OrderByDescending(y => y.Date).FirstOrDefault().Approved == 1)
            ).ToList();

            return RedirectToAction("Yudisium");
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

        [AuthorizeUser(Type = "Admin")]
        public async Task<ActionResult> Approval()
        {
            ApprovalViewModel data = new ApprovalViewModel
            {
                Certifications = certificationRepository.Get(),
                Periods = new List<Period>(),
                Statuses = new Dictionary<int, String>()
                            {
                                { (int)ApprovalStatus.Diterima, ApprovalStatus.Diterima.ToString() },
                                { (int)ApprovalStatus.Ditolak, ApprovalStatus.Ditolak.ToString() },
                                { (int)ApprovalStatus.Belum_Diverifikasi, ApprovalStatus.Belum_Diverifikasi.ToString().Replace("_", " ") }
                },
                Request = Request
            };


            if (Session[Key.APPROVAL] != null)
            {
                data.ExamScheduleRegistrationDetails = (List<ExamScheduleRegistrationDetail>)Session[Key.APPROVAL];

                SearchApprovalViewModel t = (SearchApprovalViewModel)Session[Key.APPROVAL_SEARCH];
                TempData["Certification"] = t.CertificationId;
                TempData["Period"] = t.PeriodId;
                TempData["Status"] = t.StatusId;

                Session[Key.APPROVAL] = null;
                Session[Key.APPROVAL_SEARCH] = null;

                data.Members = new List<Member>();
                foreach (var item in data.ExamScheduleRegistrationDetails.ToList())
                {
                    data.Members.Add(await data.GetMemberIn(item.ExamScheduleRegistration.MemberId));
                }
            }

            return View(data);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult SearchApproval(SearchApprovalViewModel temp)
        {
            Session[Key.APPROVAL_SEARCH] = temp;

            Session[Key.APPROVAL] = examScheduleRegistrationRepository.GetRegistrationDetails(x =>
                (temp.CertificationId == 0 ? true : x.ExamScheduleLocation.ExamSchedule.Course.CertificationId == temp.CertificationId) &&
                (temp.PeriodId == 0 ? true : x.ExamScheduleLocation.ExamSchedule.PeriodId == temp.PeriodId) &&
                (temp.StatusId == 0 ? true : 
                    (temp.StatusId == 3 ? x.ExamResultVerificationDetails.Count() == 0 :
                        (x.ExamResultVerificationDetails.Count() > 0 && x.ExamResultVerificationDetails.Where(z => z.ExamResultVerification.Approved == temp.StatusId).Count() > 0)))
            )
            .Where(x => x.ExamResultVerificationDetails.Count() > 0 || (x.ExamCases.Count() > 0
                        && x.ExamScheduleLocation.ExamSchedule.ExamDate.Add(x.ExamScheduleLocation.ExamSchedule.EndTime) < DateTime.Now
                        && x.ExamCases.Where(y => y.ExamScores.Count() == x.ExamScheduleLocation.ExamSchedule.Course.CourseHistories
                                .Where(z => (z.ValidTo != null && x.ExamCorrectors.Count() > 0 && x.ExamCorrectors.FirstOrDefault().GeneratedAt < z.ValidTo) || z.ValidTo == null).OrderBy(z => z.Id).FirstOrDefault().CorrectorCount).Count() >= x.ExamCases
                            .Where(z => z.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() != "pilihan ganda").Count()
                        && (x.ExamCases.Where(y => y.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() != "pilihan ganda").Count() <= 0 ? 
                            true : x.ExamScheduleLocation.ExamSchedule.Course.CourseHistories
                                .Where(z => (z.ValidTo != null && x.ExamCorrectors.Count() > 0 && x.ExamCorrectors.LastOrDefault().GeneratedAt < z.ValidTo) || z.ValidTo == null).OrderBy(z => z.Id).FirstOrDefault().CorrectorCount > 0)))

            //.Where(x => examScoreRepository.Get(y => y.ExamCase.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == x.ExamScheduleLocation.ExamScheduleId
            //    && y.MemberId == x.ExamScheduleRegistration.MemberId).Select(y => y.ExamCaseId).Distinct().Count() >= x.ExamCases
            //           .Where(z => z.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "isian"
            //                    || z.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "kasus").Count())
            .ToList();

            return RedirectToAction("Approval");
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Approval(ApprovalPostViewModel temp)
        {
            ExamResultVerification y = new ExamResultVerification
            {
                Approved = temp.Status,
                Date = DateTime.Now,
                UserId = CurrAdmin().Id
            };

            foreach (var item in temp.Ids.Where(x => x.Value))
            {
                ExamResultVerificationDetail c = new ExamResultVerificationDetail
                {
                    ExamScheduleRegistrationDetailId = item.Key
                };
                y.ExamResultVerificationDetails.Add(c);
            }

            examScoreRepository.AddVerification(y);

            return ResponseJson("successAndRedirect", "Persetujuan hasil ujian telah disimpan", Url.Action("Approval"));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult GetDetailScore(string scheduleId, string memberId)
        {
            string[] tempId = scheduleId.Split('#');

            int examScheduleId = Int32.Parse(tempId[0]);
            int correctorId = Int32.Parse(tempId[1]);

            int courseId = examScheduleRegistrationRepository.GetRegistrationDetails(x =>
                x.ExamScheduleLocation.ExamScheduleId == examScheduleId).FirstOrDefault().ExamScheduleLocation.ExamSchedule.CourseId;

            ExamCase tempExamCase = examCaseRepository.Get(x => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == examScheduleId
                && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId
            ).FirstOrDefault();

            List<CaseSettingDetail> caseSettings = caseSettingRepository.Get(x => x.CourseId == courseId).Where(x =>
                (x.ValidTo != null && tempExamCase != null && x.ValidTo > tempExamCase.GeneratedAt) || x.ValidTo == null)
                .OrderBy(x => x.Id)
                .FirstOrDefault().CaseSettingDetails
                .ToList();

            //List<CaseSettingDetail> caseSettings = caseSettingRepository.GetCaseSettingDetails(x =>
            //        x.CaseSetting.CourseId == courseId).ToList();
            float totalDuration = caseSettings.Sum(x => x.Duration);

            List<object> data = new List<object>();
            foreach (var it in caseSettings.Select(x => x.CaseType).Distinct().OrderBy(x => x.Name).ToList())
            {
                float total = 0;

                List<ExamCase> examCases = examCaseRepository.Get(x =>
                    x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == examScheduleId 
                    && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId
                    && x.Case.CaseMakerDetail.CaseMaking.CaseTypeId == it.Id
                ).ToList();

                float duration = caseSettings.Where(x => x.CaseTypeId == it.Id)
                    .FirstOrDefault().Duration;

                foreach (var item in examCases)
                {
                    if (item.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "pilihan ganda")
                    {
                        total += item.ExamAnswers.Where(x => x.MemberId == memberId).Count() <= 0 ? 0 : (item.Case.CaseChoiceId == item.ExamAnswers.Where(x => x.MemberId == memberId).LastOrDefault().AnswerChoiceId ? 100 : 0);
                    }
                    else
                    {
                        int id = item.Id;
                        if (examScoreRepository.Get(x => x.ExamCaseId == id && x.MemberId == memberId && x.CorrectorId == correctorId).Count() <= 0)
                        {
                            return ResponseJson("error", "Nilai belum selesai di koreksi");
                        }
                        total += examScoreRepository.Get(x => x.MemberId == memberId && x.CorrectorId == correctorId && x.ExamCaseId == id).Count() <= 0 ? 0 :
                            examScoreRepository.Get(x => x.MemberId == memberId && x.CorrectorId == correctorId && x.ExamCaseId == id).OrderBy(x => x.Date).FirstOrDefault().Score;
                    }
                }

                data.Add(new
                {
                    CaseType = it.Name,
                    Score = total / (float)examCases.Count(),
                    Weight = (duration / totalDuration)
                });
            }

            return ResponseJson("success", JsonSerialize(data));
        }
    }
}