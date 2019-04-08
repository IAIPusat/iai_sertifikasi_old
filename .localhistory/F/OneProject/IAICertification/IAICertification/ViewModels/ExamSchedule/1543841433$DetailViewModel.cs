using IAICertification.Repositories;
using IAICertification.WebServices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.ExamSchedule
{
    public class DetailViewModel
    {
        private MemberWebService memberWebService;
        private CertificationRepository certificationRepository;
        private MembershipStatusRepository membershipStatusRepository;

        public Models.ExamSchedule ExamSchedule { get; set; }

        public HttpRequestBase Request { get; set; }

        public string GetExamMemberId(string memberId, int certificationId)
        {
            return certificationRepository.GetMembers(x => x.MemberId == memberId &&
                x.CertificationId == certificationId).FirstOrDefault().ExamMemberId;
        }

        public string GetMembershipStatus(int count)
        {
            return membershipStatusRepository.Get(x => x.Count == count).FirstOrDefault().Name;
        }

        public Models.Member GetMember(string email)
        {
            return memberWebService.GetMember(this.Request, email);
        }
    }
}