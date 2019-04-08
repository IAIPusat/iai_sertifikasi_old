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
        YudisiumRepository yudisiumRepository;
        ExamScoreRepository examScoreRepository;
        CaseSettingRepository caseSettingRepository;
        ExamCaseRepository examCaseRepository;
        ExamScheduleRegistrationRepository examScheduleRegistrationRepository;

        public APIController()
        {
            yudisiumRepository = YudisiumRepository.GetInstance();
            examScoreRepository = ExamScoreRepository.GetInstance();
            caseSettingRepository = CaseSettingRepository.GetInstance();
            examCaseRepository = ExamCaseRepository.GetInstance();
            examScheduleRegistrationRepository = ExamScheduleRegistrationRepository.GetInstance();
        }

        public int GetScore(int scheduleId, string memberId)
        {
            int courseId = examScheduleRegistrationRepository.GetRegistrationDetails(x =>
                x.ExamScheduleLocation.ExamScheduleId == scheduleId).FirstOrDefault().ExamScheduleLocation.ExamSchedule.CourseId;

            List<CaseSettingDetail> caseSettings = caseSettingRepository.GetCaseSettingDetails(x =>
                    x.CaseSetting.CourseId == courseId).ToList();
            float totalDuration = caseSettings.Sum(x => x.Duration);

            float score = 0;
            foreach (var it in caseSettings.Select(x => x.CaseType).Distinct().ToList())
            {
                float total = 0;

                //List<ExamCase> examCases = examCaseRepository.GetMany(x =>
                //    x.ExamCaseSubHeader.ExamCaseHeader.TypeId == it.Id &&
                //    x.ExamCaseSubHeader.ExamCaseHeader.ExamId == scheduleId).ToList();

                List<ExamCase> examCases = examCaseRepository.Get(x =>
                    x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId 
                    && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId
                    && x.Case.CaseMakerDetail.CaseMaking.CaseTypeId == it.Id
                ).ToList();

                float duration = caseSettings.Where(x => x.CaseTypeId == it.Id)
                    .FirstOrDefault().Duration;

                foreach (var item in examCases)
                {
                    //if (item.ExamCaseSubHeader.ExamCaseHeader.CaseType.Name.ToLower() == "pilihan ganda")
                    //{
                    //    total += item.ExamAnswers.Count() <= 0 ? 0 : (item.Case.CaseChoiceId == item.ExamAnswers.LastOrDefault().AnswerChoiceId ? 100 : 0);
                    //}
                    if (item.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "pilihan ganda")
                    {
                        total += item.ExamAnswers.Where(x => x.MemberId == memberId).Count() <= 0 ? 0 : (item.Case.CaseChoiceId == item.ExamAnswers.Where(x => x.MemberId == memberId).LastOrDefault().AnswerChoiceId ? 100 : 0);
                    }
                    else
                    {
                        int id = item.Id;
                        if (examScoreRepository.Get(x => x.ExamCaseId == id && x.MemberId == memberId).Count() <= 0)
                        {
                            return -1;
                        }
                        total += examScoreRepository.Get(x => x.MemberId == memberId && x.ExamCaseId == id).Count() <= 0 ? 0 :
                            examScoreRepository.Get(x => x.MemberId == memberId && x.ExamCaseId == id).OrderBy(x => x.Date).FirstOrDefault().Score;
                        //total += item.ExamAnswers.Count() <= 0 ? 0 : item.ExamAnswers.Where(x => x.MemberId == memberId).FirstOrDefault().ExamScores.OrderBy(x => x.Date).FirstOrDefault().Score;
                    }
                }
                score += ((total / (float)examCases.Count()) * (duration / totalDuration));
            }

            return (int)score;
        }

        public bool IsPass(int scheduleId, string memberId)
        {
            int courseId = examScheduleRegistrationRepository.GetRegistrationDetails(x =>
                x.ExamScheduleLocation.ExamScheduleId == scheduleId).FirstOrDefault().ExamScheduleLocation.ExamSchedule.CourseId;

            CaseSetting caseSetting = caseSettingRepository.Get(x => x.CourseId == courseId)
                    .FirstOrDefault();

            int score = GetScore(scheduleId, memberId);
            int pass = caseSetting.PassingGrade;

            return pass <= score;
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