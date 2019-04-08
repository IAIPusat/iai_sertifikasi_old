using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Extensions;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.Marking;
using IAICertification.WebServices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using static IAICertification.Extensions.Enums;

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
            return (User)Session[Key.USER];
        }

        [AuthorizeUser(Type = "Admin")]
        public User CurrAdmin()
        {
            return (User)Session[Key.ADMIN];
        }

        [AuthorizeUser(Type = "Tutor")]
        public ActionResult Index()
        {
            Session["Marking Index View Model"] = null;

            IndexViewModel model = new IndexViewModel();

            // sementara ambil tembak langsung idnya
            int USERID = CurrUser().Id;

            model.Histories = new List<CorrectionHistory>();

            List<ExamSchedule> examSchedules = examCorrectorRepository.Get(x => x.CorrectorId == USERID).Select(x => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule).Distinct().ToList();
            foreach (var sch in examSchedules)
            {
                List<string> listOfMemberIds = new List<string>();
                List<int> listOfRegDetailIds = new List<int>();
                DateTime deadline = DateTime.MinValue;

                // find all members who participates in the exam
                foreach (var loc in sch.ExamScheduleLocations)
                {
                    foreach (var reg in loc.ExamScheduleRegistrationDetails)
                    {
                        if (reg.ExamScheduleVerifications.Where(x => x.Approved == 1).FirstOrDefault() != null)
                        {
                            if (!listOfMemberIds.Contains(reg.ExamScheduleRegistration.MemberId) && examCorrectorRepository.Get(x => x.CorrectorId == USERID && x.ExamScheduleRegistrationDetailId == reg.Id).Count() > 0)
                            {
                                listOfMemberIds.Add(reg.ExamScheduleRegistration.MemberId);

                                listOfRegDetailIds.Add(reg.Id);

                                deadline = reg.ExamCorrectors.Select(x => x.Deadline).Distinct().FirstOrDefault().Value;
                            }
                        }
                    }
                }

                int numberOfExaminee = listOfMemberIds.Count();

                int numberOfCorrectionDone = 0;

                // find all info about the exam for each members
                for (int i = 0; i < listOfMemberIds.Count(); i++)
                {
                    var memId = listOfMemberIds[i];
                    var regisDetailId = listOfRegDetailIds[i];

                    ExamScheduleRegistrationDetail detail = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.Id == regisDetailId).FirstOrDefault();

                    bool essayDone = true;
                    List<ExamCase> essayCase = detail.ExamCases.Where(x => x.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "isian").ToList();
                    foreach (var c in essayCase)
                    {
                        //search user answer
                        if (examScoreRepository.Get(x => x.ExamCaseId == c.Id && x.MemberId == memId && x.CorrectorId == USERID).Count() <= 0)
                        {
                            essayDone = false;
                            break;
                        }
                    }

                    bool casesDone = true;
                    List<ExamCase> casesCase = detail.ExamCases.Where(x => x.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "kasus").ToList();
                    foreach (var c in casesCase)
                    {
                        //search user answer
                        if (examScoreRepository.Get(x => x.ExamCaseId == c.Id && x.MemberId == memId && x.CorrectorId == USERID).Count() <= 0)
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
                history.Status = (numberOfCorrectionDone != numberOfExaminee) ? "Belum Selesai" : "Selesai";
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
            if (Session["Marking Index View Model"] == null)
            {
                if (!id.HasValue)
                {
                    model.Certifications = examCorrectorRepository.Get(x => x.CorrectorId == user_id)
                            .Select(x => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.Course.Certification).Distinct().ToList();
                    model.Periods = new List<Period>();
                    model.Courses = new List<Course>();
                    model.ExamDates = new List<DateTime>();
                    model.StartTimes = new List<String>();
                    model.Exams = new List<ExamScoresHistory>();
                }
                else
                {
                    ExamSchedule examSchedule = examScheduleRepository.Find(id.Value);
                    model.Certifications = examCorrectorRepository.Get(x => x.CorrectorId == user_id)
                            .Select(x => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.Course.Certification).Distinct().ToList();
                    model.Periods = periodRepository.Get(x => x.Id == examSchedule.PeriodId).ToList();
                    model.ExamDates = examScheduleRepository.Get(x => x.Id == id).Select(x => x.ExamDate).ToList();
                    model.Courses = examScheduleRepository.Get(x => x.Id == id).Select(x => x.Course).ToList();
                    model.StartTimes = examScheduleRepository.Get(x => x.Id == id).Select(x => x.StartTime.ToTime()).ToList();

                    var USERID = CurrUser().Id;

                    List<string> listOfMemberIds = new List<string>();
                    List<int> listOfRegDetailIds = new List<int>();

                    DateTime zero = DateTime.MinValue;

                    List<ExamCorrector> examCorrectors = examCorrectorRepository.Get(x =>
                                                                x.CorrectorId == USERID
                                                                && (x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.Course.CertificationId == examSchedule.Course.CertificationId)
                                                                && (x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.CourseId == examSchedule.CourseId)
                                                                && (x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.PeriodId == examSchedule.PeriodId)
                                                                && (x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.ExamDate == examSchedule.ExamDate))
                                                                .Where(x => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.StartTime == examSchedule.StartTime)
                                                                .ToList();

                    listOfRegDetailIds = examCorrectors.Select(x => x.ExamScheduleRegistrationDetailId).ToList();
                    listOfMemberIds = examCorrectors.Select(x => x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId).ToList();

                    List<ExamScoresHistory> exams = new List<ExamScoresHistory>();
                    // find all info about the exam for each members
                    for (int i = 0; i < listOfRegDetailIds.Count(); i++)
                    {
                        var memId = listOfMemberIds[i];
                        int detailId = listOfRegDetailIds[i];

                        var reg = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.Id == detailId).FirstOrDefault();

                        int multipleChoiceScoreCorrect = 0;
                        int multipleChoiceScoreTotal = 0;

                        List<ExamCase> multipleChoiceCase = reg.ExamCases.Where(x => x.Case.CaseMakerDetail.CaseMaking.CaseType.Name == "Pilihan Ganda").ToList();
                        foreach (var c in multipleChoiceCase)
                        {
                            //search user answer
                            ExamAnswer ans = examAnswerRepository.Get(x => x.ExamCaseId == c.Id && x.MemberId == memId).FirstOrDefault();
                            if (ans != null && ans.AnswerChoiceId == c.Case.CaseChoiceId)
                            {
                                multipleChoiceScoreCorrect++;
                            }

                            multipleChoiceScoreTotal++;
                        }

                        int essayScores = 0;
                        int essayScoresTotal = 0;
                        List<ExamCase> essayCase = reg.ExamCases.Where(x => x.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "isian").ToList();
                        foreach (var c in essayCase)
                        {
                            //search user answer
                            if (examScoreRepository.Get(x => x.ExamCaseId == c.Id && x.MemberId == memId && x.CorrectorId == USERID).Count() > 0)
                            {
                                essayScores += examScoreRepository.Get(x => x.ExamCaseId == c.Id && x.MemberId == memId && x.CorrectorId == USERID).FirstOrDefault().Score;
                            }

                            essayScoresTotal += 100;
                        }

                        int casesScores = 0;
                        int casesScoresTotal = 0;
                        List<ExamCase> casesCase = reg.ExamCases.Where(x => x.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "kasus").ToList();
                        foreach (var c in casesCase)
                        {
                            //search user answer
                            if (examScoreRepository.Get(x => x.ExamCaseId == c.Id && x.MemberId == memId && x.CorrectorId == USERID).Count() > 0)
                            {
                                casesScores += examScoreRepository.Get(x => x.ExamCaseId == c.Id && x.MemberId == memId && x.CorrectorId == USERID).FirstOrDefault().Score;
                            }

                            casesScoresTotal += 100;
                        }

                        ExamScoresHistory h = new ExamScoresHistory();
                        h.Member = await memberWebService.GetMember(Request, listOfMemberIds[i]);
                        h.RegistrationDetailId = detailId;
                        h.ExamMemberId = certificationRepository.GetMembers(x => x.CertificationId == reg.ExamScheduleLocation.ExamSchedule.Course.CertificationId && x.MemberId == reg.ExamScheduleRegistration.MemberId)
                            .Where(x => reg.ExamScheduleRegistration.Date >= x.Date
                                && reg.ExamScheduleRegistration.Date <= x.Date.AddYears(x.Certification.Duration)
                            )
                            .LastOrDefault().ExamMemberId;
                        if (multipleChoiceScoreTotal != 0)
                        {
                            h.MultipleChoiceScore = (multipleChoiceScoreCorrect * 100 / multipleChoiceScoreTotal);
                        }
                        if (essayScoresTotal != 0)
                        {
                            h.EssayScore = (essayScores * 100 / essayScoresTotal);
                        }
                        if (casesScoresTotal != 0)
                        {
                            h.CasesScore = (casesScores * 100 / casesScoresTotal);
                        }
                        h.MultipleChoiceCount = multipleChoiceScoreTotal;
                        h.EssayCount = essayScoresTotal / 100;
                        h.CasesCount = casesScoresTotal / 100;

                        exams.Add(h);
                    }

                    model.Exams = exams;

                    TempData["CertificationId"] = examSchedule.Course.Certification.Id;
                    TempData["PeriodId"] = examSchedule.PeriodId;
                    TempData["CourseId"] = examSchedule.CourseId;
                    TempData["ExamDate"] = examSchedule.ExamDate.ToShortDateString();
                    TempData["StartTime"] = examSchedule.StartTime.ToTime();
                }
            }
            else
            {
                model = (IndexViewModel)Session["Marking Index View Model"];

                List<string> listOfMemberIds = new List<string>();
                List<int> listOfRegDetailIds = new List<int>();

                DateTime zero = DateTime.MinValue;

                List<ExamCorrector> examCorrectors = examCorrectorRepository.Get(x =>
                                                            x.CorrectorId == user_id
                                                            && (model.CertificationId == 0 ? true : x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.Course.CertificationId == model.CertificationId)
                                                            && (model.CourseId == 0 ? true : x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.CourseId == model.CourseId)
                                                            && (model.PeriodId == 0 ? true : x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.PeriodId == model.PeriodId)
                                                            && (model.ExamDate == zero ? true : x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.ExamDate == model.ExamDate))
                                                            .Where(x => model.StartTime.CompareTo(TimeSpan.Zero) == 0 ? true : x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.StartTime == model.StartTime)
                                                            .ToList();

                listOfRegDetailIds = examCorrectors.Select(x => x.ExamScheduleRegistrationDetailId).ToList();
                listOfMemberIds = examCorrectors.Select(x => x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId).ToList();

                List<ExamScoresHistory> exams = new List<ExamScoresHistory>();
                // find all info about the exam for each members
                for (int i = 0; i < listOfRegDetailIds.Count(); i++)
                {
                    var memId = listOfMemberIds[i];
                    int detailId = listOfRegDetailIds[i];

                    var reg = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.Id == detailId).FirstOrDefault();

                    int multipleChoiceScoreCorrect = 0;
                    int multipleChoiceScoreTotal = 0;

                    List<ExamCase> multipleChoiceCase = reg.ExamCases.Where(x => x.Case.CaseMakerDetail.CaseMaking.CaseType.Name == "Pilihan Ganda").ToList();
                    foreach (var c in multipleChoiceCase)
                    {
                        //search user answer
                        ExamAnswer ans = examAnswerRepository.Get(x => x.ExamCaseId == c.Id && x.MemberId == memId).FirstOrDefault();
                        if (ans != null && ans.AnswerChoiceId == c.Case.CaseChoiceId)
                        {
                            multipleChoiceScoreCorrect++;
                        }

                        multipleChoiceScoreTotal++;
                    }

                    int essayScores = 0;
                    int essayScoresTotal = 0;
                    List<ExamCase> essayCase = reg.ExamCases.Where(x => x.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "isian").ToList();
                    foreach (var c in essayCase)
                    {
                        //search user answer
                        if (examScoreRepository.Get(x => x.ExamCaseId == c.Id && x.MemberId == memId && x.CorrectorId == user_id).Count() > 0)
                        {
                            essayScores += examScoreRepository.Get(x => x.ExamCaseId == c.Id && x.MemberId == memId && x.CorrectorId == user_id).FirstOrDefault().Score;
                        }

                        essayScoresTotal += 100;
                    }

                    int casesScores = 0;
                    int casesScoresTotal = 0;
                    List<ExamCase> casesCase = reg.ExamCases.Where(x => x.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "kasus").ToList();
                    foreach (var c in casesCase)
                    {
                        //search user answer
                        if (examScoreRepository.Get(x => x.ExamCaseId == c.Id && x.MemberId == memId && x.CorrectorId == user_id).Count() > 0)
                        {
                            casesScores += examScoreRepository.Get(x => x.ExamCaseId == c.Id && x.MemberId == memId && x.CorrectorId == user_id).FirstOrDefault().Score;
                        }

                        casesScoresTotal += 100;
                    }

                    ExamScoresHistory h = new ExamScoresHistory();
                    h.Member = await memberWebService.GetMember(Request, listOfMemberIds[i]);
                    h.RegistrationDetailId = detailId;
                    h.ExamMemberId = certificationRepository.GetMembers(x => x.CertificationId == reg.ExamScheduleLocation.ExamSchedule.Course.CertificationId && x.MemberId == reg.ExamScheduleRegistration.MemberId)
                    .Where(x => reg.ExamScheduleRegistration.Date >= x.Date
                        && reg.ExamScheduleRegistration.Date <= x.Date.AddYears(x.Certification.Duration)
                    )
                    .LastOrDefault().ExamMemberId;
                    if (multipleChoiceScoreTotal != 0)
                    {
                        h.MultipleChoiceScore = (multipleChoiceScoreCorrect * 100 / multipleChoiceScoreTotal);
                    }
                    if (essayScoresTotal != 0)
                    {
                        h.EssayScore = (essayScores * 100 / essayScoresTotal);
                    }
                    if (casesScoresTotal != 0)
                    {
                        h.CasesScore = (casesScores * 100 / casesScoresTotal);
                    }
                    h.MultipleChoiceCount = multipleChoiceScoreTotal;
                    h.EssayCount = essayScoresTotal / 100;
                    h.CasesCount = casesScoresTotal / 100;

                    exams.Add(h);
                }

                model.Exams = exams;

                TempData["CertificationId"] = model.CertificationId;
                TempData["PeriodId"] = model.PeriodId;
                TempData["CourseId"] = model.CourseId;
                TempData["ExamDate"] = model.ExamDate.ToShortDateString();
                TempData["StartTime"] = model.StartTime.ToTime();
            }
            

            return View(model);
        }
        
        [AuthorizeUser(Type = "Tutor")]
        public ActionResult GetCourseByMarking(SearchMarkingViewModel data)
        {
            int user_id = CurrUser().Id;

            var courses = examCorrectorRepository.Get(x => x.CorrectorId == user_id 
                                                && (data.Certification == 0 ? true : x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.Course.CertificationId == data.Certification))
                                            .Select(x => new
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

            var periods = examCorrectorRepository.Get(x => x.CorrectorId == user_id 
                                                && (data.Certification == 0 ? true : x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.Course.CertificationId == data.Certification)
                                                && (data.Course == 0 ? true : x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.CourseId == data.Course))
                                            .Select(x => new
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

            var examDates = examCorrectorRepository.Get(x => x.CorrectorId == user_id
                                                && (data.Certification == 0 ? true : x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.Course.CertificationId == data.Certification)
                                                && (data.Course == 0 ? true : x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.CourseId == data.Course)
                                                && (data.Period == 0 ? true : x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.PeriodId == data.Period))
                                            .Select(x => new
                                            {
                                                Id = x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.ExamDate.ToShortDateString(),
                                                Name = x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.ExamDate.ToShortDateString()
                                            }).Distinct().ToList();

            return ResponseJson("select", JsonSerialize(examDates));
        }

        [AuthorizeUser(Type = "Tutor")]
        public ActionResult GetExamTimeByMarking(SearchMarkingViewModel data)
        {
            int user_id = CurrUser().Id;

            var examTimes = examCorrectorRepository.Get(x => x.CorrectorId == user_id
                                                && (data.Certification == 0 ? true : x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.Course.CertificationId == data.Certification)
                                                && (data.Course == 0 ? true : x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.CourseId == data.Course)
                                                && (data.Period == 0 ? true : x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.PeriodId == data.Period))
                                            .Where(x => data.ExamDate == "0" ? true : x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.ExamDate.ToShortDateString() == data.ExamDate)
                                            .Select(x => new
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
            var USERID = CurrUser().Id;

            IndexViewModel model = new IndexViewModel();
            model.Certifications = examCorrectorRepository.Get(x => x.CorrectorId == USERID)
                    .Select(x => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.Course.Certification).Distinct().ToList();
            model.Periods = new List<Period>();
            model.Courses = new List<Course>();
            model.ExamDates = new List<DateTime>();
            model.StartTimes = new List<String>();
            model.Exams = new List<ExamScoresHistory>();

            //List<ExamSchedule> examSchedules = examScheduleRepository.Get()
            //    .Where(x =>
            //        (data.CertificationId == 0 ? true || x.Period.CertificationId == data.CertificationId)
            //        && (data.PeriodId == 0 || x.PeriodId == data.PeriodId)
            //        && (data.CourseId == 0 || x.CourseId == data.CourseId)
            //        && (data.ExamDate == DateTime.MinValue || x.ExamDate == data.ExamDate)
            //        && (data.StartTime.CompareTo(TimeSpan.Zero) == 0 || x.StartTime == data.StartTime)
            //        && (x.ExamScheduleLocations.Where(y => y.ExamScheduleRegistrationDetails.Where(z => z.ExamCorrectors.Where(a => a.CorrectorId == USERID).Count() > 0).Count() > 0).Count() > 0)
            //        ).ToList();

            //List<ExamSchedule> examSchFilteredByCertif = examScheduleRepository.Get()
            //    .Where(x =>
            //        (data.CertificationId == 0 || x.Period.CertificationId == data.CertificationId)
            //        && (data.PeriodId == 0 || x.PeriodId == data.PeriodId)
            //        && (data.CourseId == 0 || x.CourseId == data.CourseId)
            //        && (x.ExamScheduleLocations.Where(y => y.ExamScheduleRegistrationDetails.Where(z => z.ExamCorrectors.Where(a => a.CorrectorId == USERID).Count() > 0).Count() > 0).Count() > 0)
            //    ).ToList();

            //foreach (var examSchedule in examSchFilteredByCertif)
            //{
            //    if (!model.ExamDates.Contains(examSchedule.ExamDate))
            //    {
            //        model.ExamDates.Add(examSchedule.ExamDate);
            //    }
            //    if (!model.StartTimes.Contains(examSchedule.StartTime.Hours.ToString("00") + ":" + examSchedule.StartTime.Minutes.ToString("00")))
            //    {
            //        model.StartTimes.Add(examSchedule.StartTime.Hours.ToString("00") + ":" + examSchedule.StartTime.Minutes.ToString("00"));
            //    }
            //}

            List<string> listOfMemberIds = new List<string>();
            List<int> listOfRegDetailIds = new List<int>();

            //foreach (var sch in examSchedules)
            //{
            //    // find all members who participates in the exam
            //    foreach (var loc in sch.ExamScheduleLocations)
            //    {
            //        foreach (var reg in loc.ExamScheduleRegistrationDetails)
            //        {
            //            if (reg.ExamScheduleVerifications.Where(x => x.Approved == 1).FirstOrDefault() != null)
            //            {
            //                if (!listOfRegDetailIds.Contains(reg.Id))
            //                {
            //                    listOfMemberIds.Add(reg.ExamScheduleRegistration.MemberId);

            //                    listOfRegDetailIds.Add(reg.Id);
            //                }
            //            }
            //        }
            //    }
            //}

            DateTime zero = DateTime.MinValue;

            List<ExamCorrector> examCorrectors = examCorrectorRepository.Get(x =>
                                                        x.CorrectorId == USERID
                                                        && (data.CertificationId == 0 ? true : x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.Course.CertificationId == data.CertificationId)
                                                        && (data.CourseId == 0 ? true : x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.CourseId == data.CourseId)
                                                        && (data.PeriodId == 0 ? true : x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.PeriodId == data.PeriodId)
                                                        && (data.ExamDate == zero ? true : x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.ExamDate == data.ExamDate))
                                                        .Where(x => data.StartTime.CompareTo(TimeSpan.Zero) == 0 ? true : x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.StartTime == data.StartTime)
                                                        .ToList();

            listOfRegDetailIds = examCorrectors.Select(x => x.ExamScheduleRegistrationDetailId).ToList();
            listOfMemberIds = examCorrectors.Select(x => x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId).ToList();

            List<ExamScoresHistory> exams = new List<ExamScoresHistory>();
            // find all info about the exam for each members
            for (int i = 0; i < listOfRegDetailIds.Count(); i++)
            {
                var memId = listOfMemberIds[i];
                int id = listOfRegDetailIds[i];

                var reg = examScheduleRegistrationRepository.GetRegistrationDetails(x =>  x.Id == id).FirstOrDefault();

                int multipleChoiceScoreCorrect = 0;
                int multipleChoiceScoreTotal = 0;

                List<ExamCase> multipleChoiceCase = reg.ExamCases.Where(x => x.Case.CaseMakerDetail.CaseMaking.CaseType.Name == "Pilihan Ganda").ToList();
                foreach (var c in multipleChoiceCase)
                {
                    //search user answer
                    ExamAnswer ans = examAnswerRepository.Get(x => x.ExamCaseId == c.Id && x.MemberId == memId).FirstOrDefault();
                    if (ans != null && ans.AnswerChoiceId == c.Case.CaseChoiceId)
                    {
                        multipleChoiceScoreCorrect++;
                    }

                    multipleChoiceScoreTotal++;
                }

                int essayScores = 0;
                int essayScoresTotal = 0;
                List<ExamCase> essayCase = reg.ExamCases.Where(x => x.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "isian").ToList();
                foreach (var c in essayCase)
                {
                    //search user answer
                    if (examScoreRepository.Get(x => x.ExamCaseId == c.Id && x.MemberId == memId && x.CorrectorId == USERID).Count() > 0)
                    {
                        essayScores += examScoreRepository.Get(x => x.ExamCaseId == c.Id && x.MemberId == memId && x.CorrectorId == USERID).FirstOrDefault().Score;
                    }

                    essayScoresTotal += 100;
                }

                int casesScores = 0;
                int casesScoresTotal = 0;
                List<ExamCase> casesCase = reg.ExamCases.Where(x => x.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "kasus").ToList();
                foreach (var c in casesCase)
                {
                    //search user answer
                    if (examScoreRepository.Get(x => x.ExamCaseId == c.Id && x.MemberId == memId && x.CorrectorId == USERID).Count() > 0)
                    {
                        casesScores += examScoreRepository.Get(x => x.ExamCaseId == c.Id && x.MemberId == memId && x.CorrectorId == USERID).FirstOrDefault().Score;
                    }

                    casesScoresTotal += 100;
                }

                ExamScoresHistory h = new ExamScoresHistory();
                h.Member = await memberWebService.GetMember(Request, listOfMemberIds[i]);
                h.RegistrationDetailId = id;
                h.ExamMemberId = certificationRepository.GetMembers(x => x.CertificationId == reg.ExamScheduleLocation.ExamSchedule.Course.CertificationId && x.MemberId == reg.ExamScheduleRegistration.MemberId)
                    .Where(x => reg.ExamScheduleRegistration.Date >= x.Date
                        && reg.ExamScheduleRegistration.Date <= x.Date.AddYears(x.Certification.Duration)
                    )
                    .LastOrDefault().ExamMemberId;
                if (multipleChoiceScoreTotal != 0)
                {
                    h.MultipleChoiceScore = (multipleChoiceScoreCorrect * 100 / multipleChoiceScoreTotal);
                }
                if (essayScoresTotal != 0)
                {
                    h.EssayScore = (essayScores * 100 / essayScoresTotal);
                }
                if (casesScoresTotal != 0)
                {
                    h.CasesScore = (casesScores * 100 / casesScoresTotal);
                }
                h.MultipleChoiceCount = multipleChoiceScoreTotal;
                h.EssayCount = essayScoresTotal / 100;
                h.CasesCount = casesScoresTotal / 100;

                exams.Add(h);
            }

            model.Exams = exams;

            TempData["CertificationId"] = data.CertificationId;
            TempData["PeriodId"] = data.PeriodId;
            TempData["CourseId"] = data.CourseId;
            TempData["ExamDate"] = data.ExamDate.ToShortDateString();
            TempData["StartTime"] = data.StartTime.ToTime();

            model.CertificationId = data.CertificationId;
            model.PeriodId = data.PeriodId;
            model.CourseId = data.CourseId;
            model.ExamDate = data.ExamDate;
            model.StartTime = data.StartTime;
            Session["Marking Index View Model"] = model;

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Tutor")]
        public async Task<ActionResult> GetScoreDetail()
        {
            // sementara ambil tembak langsung idnya
            int USERID = CurrUser().Id;

            int.TryParse(Request.QueryString["id"], out int examScheduleId);

            if (examScheduleId == 0)
            {
                return Json(new { @status = "error", @message = "Invalid ID" });
            }

            ExamSchedule sch = examScheduleRepository.Get(x => x.Id == examScheduleId).FirstOrDefault();

            if (sch == null)
            {
                return Json(new { @status = "error", @message = "Schedule not Found" });
            }

            List<string> listOfMemberIds = new List<string>();
            List<int> listOfRegDetailIds = new List<int>();

            // find all members who participates in the exam
            foreach (var loc in sch.ExamScheduleLocations)
            {
                foreach (var reg in loc.ExamScheduleRegistrationDetails)
                {
                    if (reg.ExamScheduleVerifications.Where(x => x.Approved == 1).FirstOrDefault() != null)
                    {
                        if (!listOfRegDetailIds.Contains(reg.Id) && examCorrectorRepository.Get(x => x.CorrectorId == USERID && x.ExamScheduleRegistrationDetailId == reg.Id).Count() > 0)
                        {
                            listOfMemberIds.Add(reg.ExamScheduleRegistration.MemberId);

                            listOfRegDetailIds.Add(reg.Id);
                        }
                    }
                }
            }

            List<ExamScoresHistory> histories = new List<ExamScoresHistory>();
            // find all info about the exam for each members
            for (int i = 0; i < listOfMemberIds.Count(); i++)
            {
                var memId = listOfMemberIds[i];
                int id = listOfRegDetailIds[i];

                var reg = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.Id == id).FirstOrDefault();

                int multipleChoiceScoreCorrect = 0;
                int multipleChoiceScoreTotal = 0;

                List<ExamCase> multipleChoiceCase = reg.ExamCases.Where(x => x.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "pilihan ganda").ToList();
                foreach (var c in multipleChoiceCase)
                {
                    //search user answer
                    ExamAnswer ans = examAnswerRepository.Get(x => x.ExamCaseId == c.Id && x.MemberId == memId).FirstOrDefault();
                    if (ans != null && ans.AnswerChoiceId == c.Case.CaseChoiceId)
                    {
                        multipleChoiceScoreCorrect++;
                    }

                    multipleChoiceScoreTotal++;
                }

                int essayScores = 0;
                int essayScoresTotal = 0;
                //List<ExamCase> essayCase = examCaseRepository.GetQueryable().Where(x => x.ExamCaseSubHeader.ExamCaseHeader.CaseType.Name.ToLower() == "isian" && x.ExamCaseSubHeader.ExamCaseHeader.ExamSchedule.Id == sch.Id).ToList();
                List<ExamCase> essayCase = reg.ExamCases.Where(x => x.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "isian").ToList();
                foreach (var c in essayCase)
                {
                    //search user answer
                    //ExamAnswer ans = examAnswerRepository.GetQueryable().Where(x => x.ExamCaseId == c.Id && x.MemberId == memId).FirstOrDefault();
                    //if (ans != null && ans.ExamScores.Where(x => x.CorrectorId == USERID).Count() > 0)
                    if (examScoreRepository.Get(x => x.ExamCaseId == c.Id && x.MemberId == memId && x.CorrectorId == USERID).Count() > 0)
                    {
                        essayScores += examScoreRepository.Get(x => x.ExamCaseId == c.Id && x.MemberId == memId && x.CorrectorId == USERID).FirstOrDefault().Score;
                        //essayScores += ans.ExamScores.Where(x => x.CorrectorId == USERID).FirstOrDefault().Score;
                    }

                    essayScoresTotal += 100;
                }

                int casesScores = 0;
                int casesScoresTotal = 0;
                //List<ExamCase> casesCase = examCaseRepository.GetQueryable().Where(x => x.ExamCaseSubHeader.ExamCaseHeader.CaseType.Name.ToLower() == "kasus" && x.ExamCaseSubHeader.ExamCaseHeader.ExamSchedule.Id == sch.Id).ToList();
                List<ExamCase> casesCase = reg.ExamCases.Where(x => x.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "kasus").ToList();
                foreach (var c in casesCase)
                {
                    //search user answer
                    //ExamAnswer ans = examAnswerRepository.GetQueryable().Where(x => x.ExamCaseId == c.Id && x.MemberId == memId).FirstOrDefault();
                    //if (ans != null && ans.ExamScores.Where(x => x.CorrectorId == USERID).Count() > 0)
                    if (examScoreRepository.Get(x => x.ExamCaseId == c.Id && x.MemberId == memId && x.CorrectorId == USERID).Count() > 0)
                    {
                        casesScores += examScoreRepository.Get(x => x.ExamCaseId == c.Id && x.MemberId == memId && x.CorrectorId == USERID).FirstOrDefault().Score;
                        //casesScores += ans.ExamScores.Where(x => x.CorrectorId == USERID).FirstOrDefault().Score;
                    }

                    casesScoresTotal += 100;
                }

                ExamScoresHistory h = new ExamScoresHistory();
                h.Member = await memberWebService.GetMember(Request, listOfMemberIds[i]);
                h.RegistrationDetailId = id;
                h.ExamMemberId = certificationRepository.GetMembers(x => x.CertificationId == reg.ExamScheduleLocation.ExamSchedule.Course.CertificationId && x.MemberId == reg.ExamScheduleRegistration.MemberId)
                    .Where(x => reg.ExamScheduleRegistration.Date >= x.Date
                        && reg.ExamScheduleRegistration.Date <= x.Date.AddYears(x.Certification.Duration)
                    )
                    .LastOrDefault().ExamMemberId;
                //h.RegistrationDetailId = listOfRegDetailIds[i];
                if (multipleChoiceScoreTotal != 0)
                {
                    h.MultipleChoiceScore = (multipleChoiceScoreCorrect * 100 / multipleChoiceScoreTotal);
                }
                if (essayScoresTotal != 0)
                {
                    h.EssayScore = (essayScores * 100 / essayScoresTotal);
                }
                if (casesScoresTotal != 0)
                {
                    h.CasesScore = (casesScores * 100 / casesScoresTotal);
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
            int.TryParse(Request.QueryString["id"], out int examCaseId);

            if (examCaseId == 0)
            {
                return Json(new { @status = "error" }, JsonRequestBehavior.AllowGet);
            }

            ExamCase examCase = examCaseRepository.Find(examCaseId);

            if (examCase == null)
            {
                return Json(new { @status = "error" }, JsonRequestBehavior.AllowGet);
            }

            ReferenceViewModel model = new ReferenceViewModel();
            model.Case = HttpUtility.HtmlDecode(examCase.Case.Question);
            model.Answer = examCase.Case.Answer;
            model.AnswerImage = examCase.Case.AnswerImage;
            model.Image = examCase.Case.Image;
            model.Reference = examCase.Case.Reference;
            model.Syllabus = examCase.Case.SyllabusSubMaterial.Syllabu.Name;
            model.SubSyllabus = examCase.Case.SyllabusSubMaterial.Name;
            model.Course = examCase.Case.SyllabusSubMaterial.Syllabu.Course.Name;
            model.UnderstandingLevel = examCase.Case.SyllabusSubMaterial.Syllabu.UnderstandingLevel.Name;
            model.CaseDifficulty = examCase.Case.CaseDifficulty.Name;

            return Json(new { @status = "success", @data = model }, JsonRequestBehavior.AllowGet);
        }

        [AuthorizeUser(Type = "Admin")]
        public async Task<ActionResult> TrackingDetail(int id)
        {
            DetailViewModel data = new DetailViewModel
            {
                ExamCorrectors = examCorrectorRepository.Get(x =>
                    x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == id
                ).ToList(),
                Correctors = examScheduleRepository.Find(id).Users.ToList(),
                Request = Request
            };

            data.Members = new List<Member>();
            foreach (var item in data.ExamCorrectors.ToList())
            {
                data.Members.Add(await data.GetMemberIn(item.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId));
            }

            return View(data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult TrackingDetail(DetailPostViewModel temp)
        {
            if (temp.Ids == null || temp.Ids.Where(x => x.Value).Count() <= 0)
            {
                ExamCorrector examCorrector = examCorrectorRepository.Get(x =>
                    x.CorrectorId == temp.CorrectorId &&
                    x.ExamScheduleRegistrationDetailId == temp.ExamScheduleRegistrationDetailId)
                    .FirstOrDefault();

                examCorrector.Deadline = temp.Deadline;
            }
            else
            {
                foreach (var item in temp.Ids.Where(x => x.Value).ToList())
                {
                    string[] id = item.Key.Split('#');
                    int RegistrationDetailId = Int32.Parse(id[0]);
                    int CorrectorId = Int32.Parse(id[1]);

                    User u = userRepository.Find(temp.CorrectorId);
                    if (IsExists(temp.CorrectorId, RegistrationDetailId, CorrectorId))
                        return ResponseJson("error", "Korektor " + u.Username + " sudah mengoreksi peserta yang sama");

                    ExamCorrector examCorrector = examCorrectorRepository.Get(x =>
                        x.CorrectorId == CorrectorId &&
                        x.ExamScheduleRegistrationDetailId == RegistrationDetailId)
                        .FirstOrDefault();

                    examCorrector.CorrectorId = temp.CorrectorId;
                    examCorrector.Deadline = temp.Deadline;
                }
            }

            examCorrectorRepository.SaveChanges();
            return ResponseJson("success", "Korektor dan deadline berhasil diubah");
        }

        [AuthorizeUser(Type = "Admin")]
        public bool IsExists(int CorrectorId, int RegistrationDetailId, int old)
        {
            return examCorrectorRepository.Get(x =>
                        x.CorrectorId != old &&
                        x.CorrectorId == CorrectorId &&
                        x.ExamScheduleRegistrationDetailId == RegistrationDetailId).Count() > 0;
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult Tracking()
        {
            TrackingViewModel data = new TrackingViewModel
            {
                Certifications = certificationRepository.Get(),
                Statuses = new Dictionary<int, String>()
                            {
                                { (int)TrackingStatus.Selesai, TrackingStatus.Selesai.ToString() },
                                { (int)TrackingStatus.Belum_Selesai, TrackingStatus.Belum_Selesai.ToString().Replace("_", " ") },
                }
            };

            if (Session[Key.EXAM_RESULT_TRACKING] != null)
            {
                data.ExamSchedules = (List<ExamSchedule>)Session[Key.EXAM_RESULT_TRACKING];

                if (Session[Key.EXAM_RESULT_SEARCH] != null)
                {
                    TrackingPostViewModel t = (TrackingPostViewModel)Session[Key.EXAM_RESULT_SEARCH];
                    TempData["Certification"] = t.CertificationId;
                    TempData["Course"] = t.CourseId;
                    TempData["Status"] = t.StatusId;
                    TempData["StartDate"] = t.StartDate.HasValue ? t.StartDate.Value.ToShortDateString() : "";
                    TempData["EndDate"] = t.EndDate.HasValue ? t.EndDate.Value.ToShortDateString() : "";
                }
            }

            return View(data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Tracking(TrackingPostViewModel temp)
        {
            Session[Key.EXAM_RESULT_TRACKING] = examScheduleRepository.Get(x =>
                 (temp.CertificationId == 0 ? true : temp.CertificationId == x.Course.CertificationId) &&
                 (temp.CourseId == 0 ? true : temp.CourseId == x.CourseId) &&
                (temp.StartDate == null ? true : x.ExamDate >= temp.StartDate) &&
                (temp.EndDate == null ? true : x.ExamDate <= temp.EndDate)
            ).ToList();

            Session[Key.EXAM_RESULT_SEARCH] = temp;

            return RedirectToAction("Tracking");
        }
        
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Generate()
        {
            List<Certification> certifications = certificationRepository.Get();

            GenerateViewModel model = new GenerateViewModel();

            if (Session[Key.CORRECTOR_SEARCH] == null)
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
                model = (GenerateViewModel)Session[Key.CORRECTOR_SEARCH];

                GenerateViewModel data = (GenerateViewModel)Session[Key.CORRECTOR_SEARCH_DATA];
                TempData["CertificationId"] = data.CertificationId;
                TempData["PeriodId"] = data.PeriodId;
                TempData["CourseId"] = data.CourseId;
                TempData["ExamDate"] = data.ExamDate;

                Session[Key.CORRECTOR_SEARCH] = null;
                Session[Key.CORRECTOR_SEARCH_DATA] = null;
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
            model.Periods = periodRepository.Get(x => x.CertificationId == data.CertificationId).ToList();
            model.Courses = courseRepository.Get(x => x.CertificationId == data.CertificationId).ToList();
            model.ExamDates = new List<DateTime>();
            model.ExamSchedules = new List<ExamSchedule>();
            model.NumberOfExaminee = new List<int>();
            model.CorrectorDeadline = new List<DateTime>();

            List<ExamSchedule> examSchedules = examScheduleRepository.Get().Where(x => x.ExamDate.AddMinutes(x.StartTime.TotalMinutes) <= DateTime.Now).ToList();

            foreach (var examSchedule in examSchedules)
            {
                if (
                    model.Periods.Where(x => x.Id == examSchedule.PeriodId).Count() != 0
                    && model.Courses.Where(x => x.Id == examSchedule.CourseId).Count() != 0
                    )
                {
                    if (!model.ExamDates.Contains(examSchedule.ExamDate))
                    {
                        model.ExamDates.Add(examSchedule.ExamDate);
                    }
                }
            }

            foreach (var examSchedule in examSchedules)
            {
                if (
                (data.PeriodId == 0 || examSchedule.PeriodId == data.PeriodId)
                && (data.CourseId == 0 || examSchedule.CourseId == data.CourseId)
                && (data.ExamDate == DateTime.MinValue || examSchedule.ExamDate == data.ExamDate)
                )
                {
                    model.ExamSchedules.Add(examSchedule);

                    int numberOfExaminee = 0;
                    bool deadlineSet = false;

                    foreach (var loc in examSchedule.ExamScheduleLocations)
                    {
                        foreach (var det in loc.ExamScheduleRegistrationDetails)
                        {
                            if (det.ExamScheduleVerifications.Where(x => x.Approved == 1).FirstOrDefault() != null)
                            {
                                numberOfExaminee++;

                                if (!deadlineSet)
                                {
                                    ExamCorrector corrector = det.ExamCorrectors.Where(x => x.Deadline.Value != null && x.Deadline.Value != DateTime.MinValue).FirstOrDefault();
                                    if (corrector != null)
                                    {
                                        model.CorrectorDeadline.Add(corrector.Deadline.Value);
                                        deadlineSet = true;
                                    }
                                }
                            }
                        }
                    }
                    if (deadlineSet == false)
                    {
                        model.CorrectorDeadline.Add(DateTime.MinValue);
                    }
                    model.NumberOfExaminee.Add(numberOfExaminee);
                }
            }

            Session[Key.CORRECTOR_SEARCH] = model;
            Session[Key.CORRECTOR_SEARCH_DATA] = data;

            return ResponseJson("redirect", Url.Action("Generate"));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult SubmitReset(GenerateViewModel data)
        {
            if (data.ExamSchedules == null)
            {
                data.ExamSchedules = examScheduleRepository.Get(x =>
                    x.Course.CertificationId == data.CertificationId &&
                    x.CourseId == data.CourseId &&
                    x.PeriodId == data.PeriodId &&
                    x.ExamDate == data.ExamDate
                )
                .Where(x => x.ExamScheduleLocations.SelectMany(y => y.ExamScheduleRegistrationDetails).SelectMany(y => y.ExamCases)
                            .Where(y => y.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() != "pilihan ganda").Distinct().Count() > 0)
                .ToList();
            }

            if (data.ExamSchedules != null)
            {
                foreach (var schedule in data.ExamSchedules)
                {
                    List<Models.ExamScheduleRegistrationDetail> details = schedule.ExamScheduleLocations
                            .SelectMany(x => x.ExamScheduleRegistrationDetails)
                            .Where(x => x.ExamScheduleVerifications.Where(y => y.Approved == 1).Count() > 0)
                            .Distinct().ToList();

                    foreach (var detail in details)
                    {
                        List<ExamCorrector> examCorrectors = examCorrectorRepository.Get(x => x.ExamScheduleRegistrationDetailId == detail.Id).ToList();

                        foreach (var examCorrector in examCorrectors)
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
                data.ExamSchedules = examScheduleRepository.Get(x =>
                    x.Course.CertificationId == data.CertificationId &&
                    x.CourseId == data.CourseId &&
                    x.PeriodId == data.PeriodId &&
                    x.ExamDate == data.ExamDate
                )
                .Where(x => x.ExamScheduleLocations.SelectMany(y => y.ExamScheduleRegistrationDetails).SelectMany(y => y.ExamCases)
                            .Where(y => y.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() != "pilihan ganda").Distinct().Count() > 0)
                .ToList();
            }

            if (data.ExamSchedules != null)
            {
                for (int k = 0; k < data.ExamSchedules.Count(); k++)
                {
                    int schId = data.ExamSchedules[k].Id;

                    ExamSchedule schedule = examScheduleRepository.Find(schId);

                    //get all correctors for the exam
                    List<Models.User> correctorList = schedule.Users.ToList();

                    Models.ExamCorrector examCorrector = examCorrectorRepository.Get(x => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == schId).LastOrDefault();

                    //get corrector count
                    int numberOfCorrectorsPerExaminee = schedule.Course.CourseHistories.Where(x => (x.ValidTo != null && examCorrector != null && examCorrector.GeneratedAt < x.ValidTo) || x.ValidTo == null).OrderBy(x => x.Id).FirstOrDefault().CorrectorCount.Value;

                    if (correctorList.Count < numberOfCorrectorsPerExaminee)
                    {
                        return ResponseJson("error", "Jumlah korektor tidak mencukupi jumlah korektor per peserta");
                    }

                    //list exam registration details
                    List<Models.ExamScheduleRegistrationDetail> details = schedule.ExamScheduleLocations
                            .SelectMany(x => x.ExamScheduleRegistrationDetails)
                            .Where(x => x.ExamScheduleVerifications.Where(y => y.Approved == 1).Count() > 0)
                            .Distinct().ToList();
                    //foreach (var loc in schedule.ExamScheduleLocations)
                    //{
                    //    foreach (var det in loc.ExamScheduleRegistrationDetails)
                    //    {
                    //        if (det.ExamScheduleVerifications.Where(x => x.Approved == 1).Count() > 0)
                    //        {
                    //            if (!details.Contains(det))
                    //            {
                    //                details.Add(det);
                    //            }
                    //        }
                    //    }
                    //}

                    for (int i = 0; i < details.Count(); i++)
                    {
                        int temp = details[i].Id;
                        int count = examCorrectorRepository.Get(x => x.ExamScheduleRegistrationDetailId == temp).Count();

                        foreach (var item in examCorrectorRepository.Get(x => x.ExamScheduleRegistrationDetailId == temp))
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
                            while (randomCorrector == null || correctors.Where(x => randomCorrector != null && x.CorrectorId == randomCorrector.Id).Count() != 0)
                            {
                                randomCorrector = correctorList[new Random().Next(0, correctorList.Count)];
                            }
                            newCorrector.CorrectorId = randomCorrector.Id;
                            newCorrector.Deadline = data.Deadline;
                            newCorrector.GeneratedAt = DateTime.Now;

                            correctors.Add(newCorrector);
                            allCorrectors.Add(newCorrector);
                        }

                        //save all corrector
                        examCorrectorRepository.Add(correctors);
                    }

                    Email e = emailRepository.Find(1011).Clone();
                    string content_ori = e.Content;
                    string content = e.Content;

                    foreach (var item in allCorrectors.Select(x => x.CorrectorId).Distinct().ToList())
                    {
                        content = content_ori;

                        User u = userRepository.Find(item);

                        content = content.Replace("{SUBJEKUJIAN}", schedule.Course.Name.ToLower());
                        content = content.Replace("{SERTIFIKASI}", schedule.Course.Certification.Name.ToLower());
                        content = content.Replace("{TANGGALUJIAN}", schedule.ExamDate.ToShortDateString());
                        content = content.Replace("{WAKTUMULAI}", schedule.StartTime.ToTime());
                        content = content.Replace("{WAKTUSELESAI}", schedule.EndTime.ToTime());
                        content = content.Replace("{JUMLAHPESERTA}", allCorrectors.Where(x => x.CorrectorId == u.Id).Count().ToString());
                        content = content.Replace("{DEADLINE}", data.Deadline.ToShortDateString());

                        Notification n = new Notification
                        {
                            From = CurrAdmin().Id.ToString(),
                            To = u.Id.ToString(),
                            Subject = "Jadwal Koreksi Ujian",
                            SendOn = DateTime.Now,
                            Content = content,
                        };
                        notificationRepository.Add(n);

                        e.Content = content;

                        SendEmail(u.Email, e);
                        SendEmail(u.EmailIAI, e);
                    }
                }

                return ResponseJson("successAndRedirect", "Deadline berhasil diatur", Url.Action("Generate"));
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
            List<Course> courses = examScheduleRepository.Get()
                .Where(x => id == 0 ? true : x.Course.CertificationId == id)
                .Select(x => x.Course)
                .Distinct()
                .ToList();

            courses = (from x in courses
                       select new Course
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
            List<Period> periods = examScheduleRepository.Get()
                .Where(x => id == 0 ? true : x.Course.CertificationId == id &&
                        courseId == 0 ? true : x.CourseId == courseId)
                .Select(x => x.Period)
                .Distinct()
                .ToList();

            periods = (from x in periods
                       select new Period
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
            List<DateTime> dates = examScheduleRepository.Get()
                .Where(x => id == 0 ? true : x.Course.CertificationId == id &&
                        courseId == 0 ? true : x.CourseId == courseId &&
                        periodId == 0 ? true : x.PeriodId == periodId)
                .Select(x => x.ExamDate)
                .Distinct()
                .ToList();

            var datess = (from x in dates
                          select new
                          {
                              Id = x.ToShortDateString(),
                              Name = x.ToShortDateString()
                          }).ToList();

            return ResponseJson("select", JsonSerialize(datess));
        }
    }
}