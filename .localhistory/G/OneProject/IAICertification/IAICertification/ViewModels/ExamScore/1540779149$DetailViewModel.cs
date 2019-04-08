using IAICertification.Models;
using IAICertification.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using static IAICertification.Extensions.Enums;

namespace IAICertification.ViewModels.ExamScore
{
    public class DetailViewModel
    {
        MembershipStatusRepository membershipStatusRepository;
        ExamScheduleRegistrationRepository examScheduleRegistrationRepository;
        CaseSettingRepository caseSettingRepository;
        ExamCaseRepository examCaseRepository;
        CertificationRepository certificationRepository;
        ExamScoreRepository examScoreRepository;

        public DetailViewModel()
        {
            membershipStatusRepository = MembershipStatusRepository.GetInstance();
            examScheduleRegistrationRepository = ExamScheduleRegistrationRepository.GetInstance();
            examCaseRepository = ExamCaseRepository.GetInstance();
            caseSettingRepository = CaseSettingRepository.GetInstance();
            certificationRepository = CertificationRepository.GetInstance();
            examScoreRepository = ExamScoreRepository.GetInstance();
        }

        public List<Models.Certification> Certifications { get; set; }

        public List<CertificationMember> CertificationMembers { get; set; }

        public List<Models.Period> Periods { get; set; }

        public List<ExamScheduleRegistrationDetail> ExamScheduleRegistrationDetails { get; set; }

        public string MemberId { get; set; }

        public string GetMembershipStatus(int count)
        {
            return membershipStatusRepository.Get(x => x.Count == count).FirstOrDefault().Name;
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

                List<ExamCase> examCases = examCaseRepository.Get(x =>
                    x.Case.CaseMakerDetail.CaseMaking.CaseTypeId == it.Id &&
                    x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId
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
                        if (examScoreRepository.Get(x => x.ExamCaseId == id && x.MemberId == memberId).Count() <= 0)
                        {
                            return -1;
                        }
                        total += examScoreRepository.Get(x => x.MemberId == memberId && x.ExamCaseId == id).Count() <= 0 ? 0 :
                            examScoreRepository.Get(x => x.MemberId == memberId && x.ExamCaseId == id).OrderBy(x => x.Date).FirstOrDefault().Score;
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

            Models.CaseSetting caseSetting = caseSettingRepository.Get(x => x.CourseId == courseId)
                    .FirstOrDefault();

            if (caseSetting == null) return false;

            int score = GetScore(scheduleId, memberId);
            int pass = caseSetting.PassingGrade;

            return pass <= score;
        }

        public string GetStatus(int scheduleId, string memberId)
        {
            return IsPass(scheduleId, memberId) ? GraduationStatus.Lulus.ToString() : GraduationStatus.Belum_Lulus.ToString().Replace("_", " ");
        }

        public string GetCertificationStatus(int certification)
        {
            List<Course> courses = certificationRepository.Find(certification).Courses.ToList();
            foreach (var item in courses)
            {
                int passCount = examScheduleRegistrationRepository.GetRegistrationDetails(x =>
                    x.ExamScheduleLocation.ExamSchedule.CourseId == item.Id &&
                    x.ExamScheduleRegistration.MemberId == MemberId)
                    .Where(x => IsPass(x.ExamScheduleLocation.ExamScheduleId, MemberId))
                    .Select(x => x.ExamScheduleLocation.ExamSchedule.CourseId)
                    .Distinct()
                    .ToList()
                    .Count();

                return passCount >= courses.Count() ?
                            GraduationStatus.Lulus.ToString() : GraduationStatus.Belum_Lulus.ToString().Replace("_", " ");
            }

            return "";
        }

        public string GetCertificationDate(int certification)
        {
            List<Course> courses = certificationRepository.Find(certification).Courses.ToList();
            foreach (var item in courses)
            {
                List<ExamScheduleRegistrationDetail> detail = examScheduleRegistrationRepository.GetRegistrationDetails(x =>
                    x.ExamScheduleLocation.ExamSchedule.CourseId == item.Id &&
                    x.ExamScheduleRegistration.MemberId == MemberId)
                    .Where(x => IsPass(x.ExamScheduleLocation.ExamScheduleId, MemberId))
                    .ToList();

                int passCount = detail
                    .Select(x => x.ExamScheduleLocation.ExamSchedule.CourseId)
                    .Distinct()
                    .ToList()
                    .Count();

                return passCount >= courses.Count() ?
                            detail.OrderBy(x => x.ExamScheduleRegistration.Date)
                                .LastOrDefault().ExamScheduleRegistration.Date.ToShortDateString() :
                            "";
            }

            return "";
        }
    }
}