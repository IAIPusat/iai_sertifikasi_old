using System.Collections.Generic;
using System.Linq;
using System.Web;
using IAICertification.Models;
using IAICertification.Repositories;

namespace IAICertification.ViewModels.ExamSchedule
{
	public class MemberDirectoryEntry
	{
		public string Id { get; set; }
		public string EmailIAI { get; set; }
		public string MemberId { get; set; }
		public string Name { get; set; }
	}

	public class DetailViewModel
	{
		private CertificationRepository certificationRepository;

		private MembershipStatusRepository membershipStatusRepository;

		public IAICertification.Models.ExamSchedule ExamSchedule { get; set; }

		public HttpRequestBase Request { get; set; }

		public List<MemberDirectoryEntry> Members { get; set; }

		public DetailViewModel()
		{
			certificationRepository = CertificationRepository.GetInstance();
			membershipStatusRepository = MembershipStatusRepository.GetInstance();
		}

		public string GetExamMemberId(string memberId, int certificationId, IAICertification.Models.ExamScheduleRegistration examScheduleRegistration)
		{
			return (from x in certificationRepository.GetMembers((CertificationMember x) => x.MemberId == memberId && x.CertificationId == certificationId)
					where examScheduleRegistration.Date >= x.Date && examScheduleRegistration.Date <= x.Date.AddYears(x.Certification.Duration)
					select x).LastOrDefault().ExamMemberId;
		}

		public string GetMembershipStatus(int count)
		{
			return membershipStatusRepository.Get((MembershipStatu x) => x.Count == count).FirstOrDefault().Name;
		}

		public MemberDirectoryEntry GetMember(string email)
		{
			return Members.FirstOrDefault(x => System.String.Equals(x.EmailIAI, email, System.StringComparison.OrdinalIgnoreCase));
		}

	}
}
