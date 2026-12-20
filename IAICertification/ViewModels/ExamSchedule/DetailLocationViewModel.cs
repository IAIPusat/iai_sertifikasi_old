using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.WebServices;

namespace IAICertification.ViewModels.ExamSchedule
{

	public class DetailLocationViewModel
	{
		private MemberWebService memberWebService;

		private CertificationRepository certificationRepository;

		private MembershipStatusRepository membershipStatusRepository;

		public ExamScheduleLocation ExamScheduleLocation { get; set; }

		public HttpRequestBase Request { get; set; }

		public List<IAICertification.Models.Member> Members { get; set; }

		public DetailLocationViewModel()
		{
			memberWebService = MemberWebService.GetInstance();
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

		public IAICertification.Models.Member GetMember(string email)
		{
			return Members.Where((IAICertification.Models.Member x) => x.EmailIAI == email).FirstOrDefault();
		}

		public async Task<IAICertification.Models.Member> GetMemberIn(string email)
		{
			return await memberWebService.GetMember(Request, email);
		}
	}
}