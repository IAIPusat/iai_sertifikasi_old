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
    public class YudisiumViewModel
    {
        private MemberWebService memberWebService;
        private YudisiumRepository yudisiumRepository;
        private CertificationRepository certificationRepository;
        private MembershipStatusRepository membershipStatusRepository;
        private CourseRepository courseRepository;
        private ExamScheduleRegistrationRepository examScheduleRegistrationRepository;

        public YudisiumViewModel()
        {
            memberWebService = MemberWebService.GetInstance();
            yudisiumRepository = YudisiumRepository.GetInstance();
            certificationRepository = CertificationRepository.GetInstance();
            membershipStatusRepository = MembershipStatusRepository.GetInstance();
            courseRepository = CourseRepository.GetInstance();
            examScheduleRegistrationRepository = ExamScheduleRegistrationRepository.GetInstance();
        }

        public List<Models.Certification> Certifications { get; set; }

        public Dictionary<int, string> Statuses { get; set; }

        public List<ExamScheduleRegistrationDetail> ExamScheduleRegistrationDetails { get; set; }

        public string GetStatus(int courseId)
        {
            List<Models.Yudisium> yudisiums = yudisiumRepository.Get().Where(x => x.ExamScheduleRegistrationDetails.Where(y => y.Id == courseId).Count() > 0)
               .OrderBy(x => x.Date)
               .ToList();

            int status = yudisiums.Count() <= 0 ? 3 : yudisiums.LastOrDefault().Approved;
            return ((ApprovalStatus)status).ToString().Replace("_", " ");
        }

        public string GetYudisiumDate(int courseId)
        {
            List<Models.Yudisium> yudisiums = yudisiumRepository.Get(x => x.ExamScheduleRegistrationDetails.Where(y => y.Id == courseId).Count() > 0)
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

        public Models.Member GetMember(string email)
        {
            return Members.Where(x => x.EmailIAI == email).FirstOrDefault();
        }

        public async Task<Models.Member> GetMemberIn(string email)
        {
            return await memberWebService.GetMember(this.Request, email);
        }

        public HttpRequestBase Request { get; set; }

        public List<Models.Member> Members { get; set; }
    }
}