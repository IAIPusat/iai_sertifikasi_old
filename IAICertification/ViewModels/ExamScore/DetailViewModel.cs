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
        private MembershipStatusRepository membershipStatusRepository;
        private ExamScheduleRegistrationRepository examScheduleRegistrationRepository;
        private CaseSettingRepository caseSettingRepository;
        private ExamCaseRepository examCaseRepository;
        private CertificationRepository certificationRepository;
        private ExamScoreRepository examScoreRepository;
        private ExamScheduleRepository examScheduleRepository;
        private CourseRepository courseRepository;
        private ExamCorrectorRepository examCorrectorRepository;
        private ExamResultRepository examResultRepository;

        public DetailViewModel()
        {
            membershipStatusRepository = MembershipStatusRepository.GetInstance();
            examScheduleRegistrationRepository = ExamScheduleRegistrationRepository.GetInstance();
            examCaseRepository = ExamCaseRepository.GetInstance();
            caseSettingRepository = CaseSettingRepository.GetInstance();
            certificationRepository = CertificationRepository.GetInstance();
            examScoreRepository = ExamScoreRepository.GetInstance();
            examScheduleRepository = ExamScheduleRepository.GetInstance();
            courseRepository = CourseRepository.GetInstance();
            examCorrectorRepository = ExamCorrectorRepository.GetInstance();
            examResultRepository = ExamResultRepository.GetInstance();
        }

        public List<Models.Certification> Certifications { get; set; }

        public List<CertificationMember> CertificationMembers { get; set; }

        public List<Models.Period> Periods { get; set; }

        public List<ExamScheduleRegistrationDetail> ExamScheduleRegistrationDetails { get; set; }

        public string MemberId { get; set; }

        public string GetMembershipStatus(int course, string member, Models.ExamScheduleRegistrationDetail examScheduleRegistrationDetail)
        {
            int count = GetTried(course, member, examScheduleRegistrationDetail);

            return membershipStatusRepository.Get(x => x.Count == count).FirstOrDefault().Name;
        }


        public int GetTried(int course, string member, Models.ExamScheduleRegistrationDetail examScheduleRegistrationDetail)
        {
            // Jika berdasarkan membershiptype
            //return examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == member
            //        && x.ExamScheduleRegistration.MembershipTypeId == membershipTypeId)
            //    .Where(x => GetExamScheduleLocation(x.ExamScheduleLocationId).ExamSchedule.CourseId == course)
            //    .Count();

            // jika berdasarkan masa berlaku sertifikasi
            Models.ExamScheduleRegistration examScheduleRegistration = examScheduleRegistrationDetail.ExamScheduleRegistration;

            int cId = courseRepository.Find(course).CertificationId;
            CertificationMember cm = certificationRepository.GetMembers(x => x.MemberId == member && x.CertificationId == cId)
                .Where(x => examScheduleRegistration.Date >= x.Date
                    && examScheduleRegistration.Date <= x.Date.AddYears(x.Certification.Duration)
                )
                .LastOrDefault();

            return examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == member)
                .Where(x => x.ExamScheduleLocation.ExamSchedule.CourseId == course
                    && x.ExamScheduleRegistration.Date >= cm.Date
                    && x.ExamScheduleRegistration.Date <= cm.Date.AddYears(cm.Certification.Duration))
                .ToList().FindIndex(x => x.Id == examScheduleRegistrationDetail.Id);

            // jika keduanya
            //int cId = courseRepository.Find(course).CertificationId;
            //CertificationMember cm = certificationRepository.GetMembers(x => x.MemberId == member && x.CertificationId == cId).LastOrDefault();

            //return examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == member
            //        && x.ExamScheduleRegistration.MembershipTypeId == membershipTypeId)
            //    .Where(x => GetExamScheduleLocation(x.ExamScheduleLocationId).ExamSchedule.CourseId == course
            //        && x.ExamScheduleRegistration.Date >= cm.Date)
            //    .Count();

            // default
            //return examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == member)
            //    .Where(x => GetExamScheduleLocation(x.ExamScheduleLocationId).ExamSchedule.CourseId == course)
            //    .ToList()
            //    .FindIndex(x => x.Id == id);
        }

        public int GetScore(int scheduleId, string memberId)
        {
            Models.ExamResult examResult = examResultRepository.Get(x => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId
                && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId
            ).OrderBy(x => x.Id).LastOrDefault() ?? new Models.ExamResult { TotalScore = 0 };

            return examResult.TotalScore;
            //Models.ExamSchedule examSchedule = examScheduleRepository.Find(scheduleId);
            //int maxScore = 0;

            //List<Models.User> users = new List<Models.User>();
            //users.Add(new Models.User { Id = -1 });

            ////foreach (var i in (examSchedule.Users.ToList().Count() > 0 ? examSchedule.Users.ToList() : users.ToList()))
            //List<ExamCorrector> examCorrectors = examCorrectorRepository.Get(x => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId
            //    && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId
            //).ToList();

            //ExamCorrector temp = examCorrectors.LastOrDefault();

            //List<Models.User> correctors = examCorrectors.Count() == examSchedule.Course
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

            //if (caseSetting == null) return false;

            //int score = GetScore(scheduleId, memberId);
            //int pass = caseSetting.PassingGrade;

            //return pass <= score;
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