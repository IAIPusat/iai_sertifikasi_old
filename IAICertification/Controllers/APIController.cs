using IAICertification.Models;
using IAICertification.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace IAICertification.Controllers
{
    public class APIController : BaseController
    {
        private YudisiumRepository yudisiumRepository;
        private ExamScoreRepository examScoreRepository;
        private CaseSettingRepository caseSettingRepository;
        private ExamCaseRepository examCaseRepository;
        private ExamScheduleRegistrationRepository examScheduleRegistrationRepository;
        private ExamScheduleRepository examScheduleRepository;
        private ExamCorrectorRepository examCorrectorRepository;
        private ExamResultRepository examResultRepository;


        public APIController()
        {
            yudisiumRepository = YudisiumRepository.GetInstance();
            examScoreRepository = ExamScoreRepository.GetInstance();
            caseSettingRepository = CaseSettingRepository.GetInstance();
            examCaseRepository = ExamCaseRepository.GetInstance();
            examScheduleRegistrationRepository = ExamScheduleRegistrationRepository.GetInstance();
            examScheduleRepository = ExamScheduleRepository.GetInstance();
            examCorrectorRepository = ExamCorrectorRepository.GetInstance();
            examResultRepository = ExamResultRepository.GetInstance();
        }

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
            //    int courseId = examSchedule.CourseId;

            //    ExamCase tempExamCase = examCaseRepository.Get(x => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId
            //        && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId
            //    ).FirstOrDefault();

            //    List<CaseSettingDetail> caseSettings = caseSettingRepository.Get(x => x.CourseId == courseId).Where(x => 
            //        (x.ValidTo != null && tempExamCase != null && x.ValidTo > tempExamCase.GeneratedAt) || x.ValidTo == null)
            //        .OrderBy(x => x.Id)
            //        .FirstOrDefault().CaseSettingDetails
            //        .ToList();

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

        // GET: API
        public ActionResult GetMemberCertification(String memberId)
        {
            try
            {
                List<Certification> certifications = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == memberId)
                    .Select(x => x.ExamScheduleLocation.ExamSchedule.Course.Certification).ToList();

                Dictionary<Certification, string> result = new Dictionary<Certification, string>();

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
                        result.Add(item, yudisium.Date.ToShortDateString());
                    }
                }

                var res = result.Select(x => new
                {
                    IdSertifikasi = x.Key.Id,
                    NamaSertifikasi = x.Key.Name,
                    TanggalLulus = x.Value
                });

                return Content(JsonSerialize(new
                {
                    status = new
                    {
                        Code = 200,
                        Message = "success"
                    },
                    data = JsonSerialize(res)
                }), "application/json");
            }
            catch (Exception e)
            {
                return Content(JsonSerialize(new
                {
                    status = new
                    {
                        Code = 500,
                        Message = "error"
                    },
                    data = e.Message
                }), "application/json");
            }
        }
    }
}