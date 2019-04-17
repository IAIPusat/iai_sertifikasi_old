using IAICertification.ActionFilters;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.ExamResult;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace IAICertification.Controllers
{
    public class ExamResultController : BaseController
    {
        private ExamScheduleRegistrationRepository examScheduleRegistrationRepository;
        private ExamCaseRepository examCaseRepository;
        private CaseSettingRepository caseSettingRepository;
        private ExamScoreRepository examScoreRepository;
        private ExamScheduleRepository examScheduleRepository;
        private ExamCorrectorRepository examCorrectorRepository;
        private ExamResultRepository examResultRepository;

        public ExamResultController()
        {
            examScheduleRegistrationRepository = ExamScheduleRegistrationRepository.GetInstance();
            examCaseRepository = ExamCaseRepository.GetInstance();
            caseSettingRepository = CaseSettingRepository.GetInstance();
            examScoreRepository = ExamScoreRepository.GetInstance();
            examScheduleRepository = ExamScheduleRepository.GetInstance();
            examCorrectorRepository = ExamCorrectorRepository.GetInstance();
            examResultRepository = ExamResultRepository.GetInstance();
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult Index()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Index(IndexPostViewModel data)
        {
            ExamSchedule first = examScheduleRepository.Get().OrderBy(x => x.ExamDate).FirstOrDefault();
            ExamSchedule last = examScheduleRepository.Get().OrderBy(x => x.ExamDate).LastOrDefault();

            data.StartDate = data.StartDate.HasValue ? data.StartDate : first?.ExamDate;
            data.EndDate = data.EndDate.HasValue ? data.EndDate : last?.ExamDate;

            if (data.StartDate != null && data.EndDate != null)
            {
                List<ExamScheduleRegistrationDetail> details = examScheduleRegistrationRepository
                    .GetRegistrationDetails(x => x.ExamScheduleLocation.ExamSchedule.ExamDate >= data.StartDate
                    && x.ExamScheduleLocation.ExamSchedule.ExamDate <= data.EndDate).ToList();

                DateTime now = DateTime.Now;

                foreach (var detail in details)
                {
                    int score = GetScore(detail.ExamScheduleLocation.ExamScheduleId, detail.ExamScheduleRegistration.MemberId);
                    bool pass = IsPass(detail.ExamScheduleLocation.ExamScheduleId, detail.ExamScheduleRegistration.MemberId, score);

                    ExamResult examResult = new ExamResult
                    {
                        ExamScheduleRegistrationDetailId = detail.Id,
                        IsPass = pass ? 1 : 0,
                        TotalScore = score,
                        TransferDate = now
                    };
                    examResultRepository.Add(examResult);
                }
            }

            return ResponseJson("success", "Nilai akhir dan status kelulusan sudah ditransfer");
        }

        [AuthorizeUser(Type = "Admin")]
        public int GetScore(int scheduleId, string memberId)
        {
            ExamResult examResult = examResultRepository.Get(x => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId
                && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId
            ).OrderBy(x => x.Id).LastOrDefault() ?? new ExamResult { TotalScore = 0 };

            return examResult.TotalScore;
            //Models.ExamSchedule examSchedule = examScheduleRepository.Find(scheduleId);
            //int maxScore = 0;

            //List<Models.User> users = new List<Models.User>();
            //users.Add(new Models.User { Id = -1 });

            ////foreach (var i in (examSchedule.Users.ToList().Count() > 0 ? examSchedule.Users.ToList() : users.ToList()))
            //List<ExamCorrector> examCorrectors = examCorrectorRepository.Get(x => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId
            //    && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId
            //).ToList();

            //List<ExamCase> tempExamCases = examCaseRepository.Get(x => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId
            //    && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId
            //).ToList();

            //ExamCorrector temp = examCorrectors.LastOrDefault();

            //List<Models.User> correctors = examCorrectors.Count() == examSchedule.Course
            //    .CourseHistories.Where(x => (x.ValidTo != null && temp != null && x.ValidTo > temp.GeneratedAt)
            //        || x.ValidTo == null).OrderBy(x => x.Id).FirstOrDefault().CorrectorCount ? examCorrectors.Select(x => x.User).Distinct().ToList() : new List<Models.User>();

            //List<User> usedCorrectors = tempExamCases.Where(x => x.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "pilihan ganda").Count() != tempExamCases.Count() ? correctors : users.ToList();

            //foreach (var i in usedCorrectors)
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

        [AuthorizeUser(Type = "Admin")]
        public bool IsPass(int scheduleId, string memberId, int score)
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

            //Models.CaseSetting caseSetting = caseSettingRepository.Get(x => x.CourseId == courseId).Where(x =>
            //    (x.UsedUntil != null && tempExamCase != null && x.UsedUntil > tempExamCase.GeneratedAt) || x.ValidTo == null)
            //    .OrderBy(x => x.UsedUntil).ThenBy(x => x.Id)
            //    .LastOrDefault();
            ////Models.CaseSetting caseSetting = caseSettingRepository.Get(x => x.CourseId == courseId)
            ////        .FirstOrDefault();

            //int pass = caseSetting.PassingGrade;

            //return pass <= score;
        }
    }
}