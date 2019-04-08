using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.WebServices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.Marking
{
    public class DetailViewModel
    {
        private MemberWebService memberWebService;
        private CertificationRepository certificationRepository;
        private ExamScheduleRegistrationRepository examScheduleRegistrationRepository;
        private CaseSettingRepository caseSettingRepository;
        private ExamCaseRepository examCaseRepository;
        private ExamScoreRepository examScoreRepository;

        public DetailViewModel()
        {
            memberWebService = MemberWebService.GetInstance();
            certificationRepository = CertificationRepository.GetInstance();
            examScheduleRegistrationRepository = ExamScheduleRegistrationRepository.GetInstance();
            caseSettingRepository = CaseSettingRepository.GetInstance();
            examCaseRepository = ExamCaseRepository.GetInstance();
            examScoreRepository = ExamScoreRepository.GetInstance();
        }

        public List<ExamCorrector> ExamCorrectors { get; set; }

        public List<Models.User> Correctors { get; set; }

        public HttpRequestBase Request { get; set; }

        public string GetExamMemberId(string memberId, int certificationId)
        {
            return certificationRepository.GetMembers(x => x.MemberId == memberId &&
                x.CertificationId == certificationId).FirstOrDefault().ExamMemberId;
        }

        public Models.Member GetMember(string email)
        {
            return memberWebService.GetMember(this.Request, email);
        }

        public int GetScoreByCorrector(int scheduleId, string memberId, int userId)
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

                List<ExamCase> examCases = examCaseRepository.Get(x =>
                    x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId 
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
                        if (examScoreRepository.Get(x => x.ExamCaseId == id && x.MemberId == memberId && x.CorrectorId == userId).Count() <= 0)
                        {
                            return -1;
                        }
                        total += examScoreRepository.Get(x => x.MemberId == memberId && x.ExamCaseId == id && x.CorrectorId == userId).Count() <= 0 ? 0 :
                            examScoreRepository.Get(x => x.MemberId == memberId && x.ExamCaseId == id && x.CorrectorId == userId).OrderBy(x => x.Date).FirstOrDefault().Score;
                    }
                }
                score += ((total / (float)examCases.Count()) * (duration / totalDuration));
            }

            return (int)score;
        }

        public int GetScore(int scheduleId, string memberId, int caseTypeId)
        {
            int courseId = examScheduleRegistrationRepository.GetRegistrationDetails(x =>
                x.ExamScheduleLocation.ExamScheduleId == scheduleId).FirstOrDefault().ExamScheduleLocation.ExamSchedule.CourseId;

            List<CaseSettingDetail> caseSettings = caseSettingRepository.GetCaseSettingDetails(x =>
                    x.CaseSetting.CourseId == courseId).ToList();
            float totalDuration = caseSettings.Sum(x => x.Duration);

            float total = 0;

            List<ExamCase> examCases = examCaseRepository.Get(x =>
                x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId 
                && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId
                && x.Case.CaseMakerDetail.CaseMaking.CaseTypeId == caseTypeId
            ).ToList();

            float duration = caseSettings.Where(x => x.CaseTypeId == caseTypeId)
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
                    if (examScoreRepository.Get(x => x.ExamCaseId == id && x.MemberId == memberId).Count() <= 0)
                    {
                        return -1;
                    }
                    total += examScoreRepository.Get(x => x.MemberId == memberId && x.ExamCaseId == id).Count() <= 0 ? 0 :
                        examScoreRepository.Get(x => x.MemberId == memberId && x.ExamCaseId == id).OrderBy(x => x.Date).FirstOrDefault().Score;
                }
            }

            return (int)total;
        }

        public double GetHonor(Models.User user, Models.ExamSchedule examSchedule, string memberId)
        {
            int caseCount = examScoreRepository.Get(x => x.CorrectorId == user.Id && x.MemberId == memberId)
                                .Sum(x => x.User.UserTypeDetails.Where(y => y.UserType.Name.ToLower() == "korektor" 
                                            && y.CaseRole.Name.ToLower() == "soal ujian"
                                            && y.CaseTypeId == x.ExamCase.Case.CaseMakerDetail.CaseMaking.CaseTypeId).FirstOrDefault().Cost * )
                                .Select(x => x.ExamCase).Distinct().Count();
                
                //examSchedule.ExamScheduleLocations.SelectMany(x => x.ExamScheduleRegistrationDetails).SelectMany(x => x.ExamCases)
                //.Where(x => x.ExamScores.Where(y => y.CorrectorId == user.Id && y.MemberId == memberId).Count() > 0)
                //.Distinct()
                //.Count();

            double rate = (double)user.UserTypeDetails
                .Where(x => x.UserType.Name.ToLower() == "korektor" && x.CaseRole.Name.ToLower() == "soal ujian" 
                        && x.CaseType.Name.ToLower() != "pilihan ganda")
                .FirstOrDefault()
                .Cost;

            return caseCount * rate;
        }
    }
}