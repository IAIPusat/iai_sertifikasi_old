using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.WebServices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using static IAICertification.Extensions.Enums;

namespace IAICertification.ViewModels.ExamScore
{
    public class ApprovalViewModel
    {
        private MemberWebService memberWebService;
        private CertificationRepository certificationRepository;
        private MembershipStatusRepository membershipStatusRepository;
        private ExamScheduleRegistrationRepository examScheduleRegistrationRepository;
        private ExamCaseRepository examCaseRepository;
        private CaseSettingRepository caseSettingRepository;
        private ExamScoreRepository examScoreRepository;
        private ExamScheduleRepository examScheduleRepository;
        private ExamCorrectorRepository examCorrectorRepository;
        private ExamResultRepository examResultRepository;

        public ApprovalViewModel()
        {
            memberWebService = MemberWebService.GetInstance();
            certificationRepository = CertificationRepository.GetInstance();
            membershipStatusRepository = MembershipStatusRepository.GetInstance();
            examScheduleRegistrationRepository = ExamScheduleRegistrationRepository.GetInstance();
            examCaseRepository = ExamCaseRepository.GetInstance();
            caseSettingRepository = CaseSettingRepository.GetInstance();
            examScoreRepository = ExamScoreRepository.GetInstance();
            examScheduleRepository = ExamScheduleRepository.GetInstance();
            examCorrectorRepository = ExamCorrectorRepository.GetInstance();
            examResultRepository = ExamResultRepository.GetInstance();
        }

        public List<Models.Certification> Certifications { get; set; }

        public Dictionary<int, string> Statuses { get; set; }

        public List<Models.Period> Periods { get; set; }

        public List<ExamScheduleRegistrationDetail> ExamScheduleRegistrationDetails { get; set; }

        public List<Models.Member> Members { get; set; }

        public string GetStatus(int courseId)
        {
            List<ExamResultVerification> yudisiums = examScoreRepository.GetVerifications(x => x.ExamResultVerificationDetails.Select(z => z.ExamScheduleRegistrationDetail).Where(y => y.Id == courseId).Count() > 0)
               .OrderBy(x => x.Date)
               .ToList();

            int status = yudisiums.Count() <= 0 ? 3 : yudisiums.LastOrDefault().Approved;
            return ((ApprovalStatus)status).ToString().Replace("_", " ");
        }

        public string GetYudisiumDate(int courseId)
        {
            List<ExamResultVerification> yudisiums = examScoreRepository.GetVerifications(x => x.ExamResultVerificationDetails.Select(z => z.ExamScheduleRegistrationDetail).Where(y => y.Id == courseId).Count() > 0)
                .OrderBy(x => x.Date)
                .ToList();

            return yudisiums.Count() <= 0 ? "-" : yudisiums.LastOrDefault().Date.ToShortDateString();
        }

        public string GetExamMemberId(string memberId, int certificationId, Models.ExamScheduleRegistration examScheduleRegistration)
        {
            return certificationRepository.GetMembers(x => x.MemberId == memberId &&
                x.CertificationId == certificationId)
                .Where(x => examScheduleRegistration.Date >= x.Date
                    && examScheduleRegistration.Date <= x.Date.AddYears(x.Certification.Duration)
                )
                .LastOrDefault().ExamMemberId;
        }

        public string GetMembershipStatus(int count)
        {
            return membershipStatusRepository.Get(x => x.Count == count).FirstOrDefault().Name;
        }

        public Models.Member GetMember(string email)
        {
            return Members.Where(x => x.EmailIAI == email).FirstOrDefault();
        }

        public async Task<Models.Member> GetMemberIn(string email)
        {
            return await memberWebService.GetMember(this.Request, email);
        }

        public int GetScore(int scheduleId, string memberId, int caseTypeId)
        {
            if (caseTypeId < 0)
            {
                Models.ExamResult examResult = examResultRepository.Get(x => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId
                    && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId
                ).OrderBy(x => x.Id).LastOrDefault() ?? new Models.ExamResult { TotalScore = 0 };

                return examResult.TotalScore;
            }

            Models.ExamSchedule examSchedule = examScheduleRepository.Find(scheduleId);
            int maxScore = 0;

            List<Models.User> users = new List<Models.User>();
            users.Add(new Models.User { Id = -1 });

            //foreach (var i in (examSchedule.Users.ToList().Count() > 0 ? examSchedule.Users.ToList() : users.ToList()))
            List<ExamCorrector> examCorrectors = examCorrectorRepository.Get(x => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId
                && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId
            ).ToList();

            ExamCorrector temp = examCorrectors.LastOrDefault();

            List<Models.User> correctors = examCorrectors.Count() == examSchedule.Course
                .CourseHistories.Where(x => (x.ValidTo != null && temp != null && x.ValidTo > temp.GeneratedAt)
                    || x.ValidTo == null).OrderBy(x => x.Id).FirstOrDefault().CorrectorCount ? examCorrectors.Select(x => x.User).Distinct().ToList() : new List<Models.User>();

            foreach (var i in (correctors.Count() > 0 ? correctors : users.ToList()))
            {
                int courseId = examScheduleRegistrationRepository.GetRegistrationDetails(x =>
                    x.ExamScheduleLocation.ExamScheduleId == scheduleId).FirstOrDefault().ExamScheduleLocation.ExamSchedule.CourseId;

                ExamCase tempExamCase = examCaseRepository.Get(x => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId
                    && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId
                ).FirstOrDefault();

                List <CaseSettingDetail> caseSettings = caseSettingRepository.Get(x => x.CourseId == courseId).Where(x => 
                    (x.ValidTo != null && tempExamCase != null && x.ValidTo > tempExamCase.GeneratedAt) || x.ValidTo == null)
                    .OrderBy(x => x.Id)
                    .FirstOrDefault().CaseSettingDetails
                    .ToList();

                //List<CaseSettingDetail> caseSettings = caseSettingRepository.GetCaseSettingDetails(x =>
                //        x.CaseSetting.CourseId == courseId).ToList(); 
                float totalDuration = caseSettings.Sum(x => x.Duration);

                List<CaseType> types = caseSettings.Select(x => x.CaseType)
                    .Where(x => caseTypeId < 0 ? true : x.Id == caseTypeId).Distinct().ToList();

                if (types.Count() <= 0)
                    return -1;

                float score = 0;
                foreach (var it in types)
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
                        else if (i.Id > -1)
                        {
                            int id = item.Id;
                            int userid = i.Id;
                            if (examScoreRepository.Get(x => x.ExamCaseId == id && x.MemberId == memberId && x.CorrectorId == userid).Count() <= 0)
                            {
                                return -1;
                            }
                            total += examScoreRepository.Get(x => x.MemberId == memberId && x.ExamCaseId == id && x.CorrectorId == userid).Count() <= 0 ? 0 :
                                examScoreRepository.Get(x => x.MemberId == memberId && x.ExamCaseId == id && x.CorrectorId == userid).OrderBy(x => x.Date).LastOrDefault().Score;
                        }
                    }
                    score += ((total / (float)examCases.Count()) * (duration / totalDuration));
                }

                maxScore = maxScore < (int)Math.Ceiling(score) ? (int)Math.Ceiling(score) : maxScore;
            }

            return maxScore;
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

            //Models.CaseSetting caseSetting = caseSettingRepository.Get(x => x.CourseId == courseId).Where(x =>
            //    (x.UsedUntil != null && tempExamCase != null && x.UsedUntil > tempExamCase.GeneratedAt) || x.ValidTo == null)
            //    .OrderBy(x => x.UsedUntil).ThenBy(x => x.Id)
            //    .LastOrDefault();

            ////Models.CaseSetting caseSetting = caseSettingRepository.Get(x => x.CourseId == courseId)
            ////        .FirstOrDefault();

            //int score = GetScore(scheduleId, memberId, -1);
            //int pass = caseSetting.PassingGrade;

            //return pass <= score;
        }

        public string GetGraduationStatus(int scheduleId, string memberId)
        {
            return IsPass(scheduleId, memberId) ? GraduationStatus.Lulus.ToString() : GraduationStatus.Belum_Lulus.ToString().Replace("_", " ");
        }

        public HttpRequestBase Request { get; set; }
    }
}