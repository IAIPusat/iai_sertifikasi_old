using IAICertification.Repositories;
using IAICertification.WebServices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;

namespace IAICertification.ViewModels.ExamSchedule
{
    public class DetailLocationViewModel
    {
        private MemberWebService memberWebService;
        private CertificationRepository certificationRepository;
        private MembershipStatusRepository membershipStatusRepository;

        public Models.ExamScheduleLocation ExamScheduleLocation { get; set; }

        public HttpRequestBase Request { get; set; }

        public DetailLocationViewModel()
        {
            memberWebService = MemberWebService.GetInstance();
            certificationRepository = CertificationRepository.GetInstance();
            membershipStatusRepository = MembershipStatusRepository.GetInstance();
        }

        public string GetExamMemberId(string memberId, int certificationId, Models.ExamScheduleRegistration examScheduleRegistration)
        {
            return certificationRepository.GetMembers(x => x.MemberId == memberId
                && x.CertificationId == certificationId)
                .Where(x => examScheduleRegistration.Date >= x.Date
                    && examScheduleRegistration.Date <= x.Date.AddYears(x.Certification.Duration)
                )
                .LastOrDefault().ExamMemberId;
        }

        public string GetMembershipStatus(int count)
        {
            return membershipStatusRepository.Get(x => x.Count == count).FirstOrDefault().Name;
        }

        public List<Models.Member> Members { get; set; }

        public Models.Member GetMember(string email)
        {
            return Members.Where(x => x.EmailIAI == email).FirstOrDefault();
        }

        public async Task<Models.Member> GetMemberIn(string email)
        {
            return await memberWebService.GetMember(this.Request, email);
        }
    }
}