using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using IAICertification.Extensions;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.WebServices;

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

		public List<IAICertification.Models.Certification> Certifications { get; set; }

		public Dictionary<int, string> Statuses { get; set; }

		public List<ExamScheduleRegistrationDetail> ExamScheduleRegistrationDetails { get; set; }

		public HttpRequestBase Request { get; set; }

		public List<IAICertification.Models.Member> Members { get; set; }

		public YudisiumViewModel()
		{
			memberWebService = MemberWebService.GetInstance();
			yudisiumRepository = YudisiumRepository.GetInstance();
			certificationRepository = CertificationRepository.GetInstance();
			membershipStatusRepository = MembershipStatusRepository.GetInstance();
			courseRepository = CourseRepository.GetInstance();
			examScheduleRegistrationRepository = ExamScheduleRegistrationRepository.GetInstance();
		}

		public string GetStatus(int courseId)
		{
			List<Yudisium> yudisiums = (from x in yudisiumRepository.Get()
										where x.ExamScheduleRegistrationDetails.Where((ExamScheduleRegistrationDetail y) => y.Id == courseId).Count() > 0
										orderby x.Date
										select x).ToList();
			int status = ((yudisiums.Count() <= 0) ? 3 : yudisiums.LastOrDefault().Approved);
			Enums.ApprovalStatus approvalStatus = (Enums.ApprovalStatus)status;
			return approvalStatus.ToString().Replace("_", " ");
		}

		public string GetYudisiumDate(int courseId)
		{
			List<Yudisium> yudisiums = (from x in yudisiumRepository.Get((Yudisium x) => x.ExamScheduleRegistrationDetails.Where((ExamScheduleRegistrationDetail y) => y.Id == courseId).Count() > 0)
										orderby x.Date
										select x).ToList();
			if (yudisiums.Count() > 0)
			{
				return yudisiums.LastOrDefault().Date.ToString("dd MMMM yyyy");
			}
			return "-";
		}

		public string GetExamMemberId(string memberId, int certificationId, IAICertification.Models.ExamScheduleRegistration examScheduleRegistration)
		{
			return (from x in certificationRepository.GetMembers((CertificationMember x) => x.MemberId == memberId && x.CertificationId == certificationId)
					where examScheduleRegistration.Date >= x.Date && examScheduleRegistration.Date <= x.Date.AddYears(x.Certification.Duration)
					select x).LastOrDefault().ExamMemberId;
		}

		public string GetMembershipStatus(int course, string member, ExamScheduleRegistrationDetail examScheduleRegistrationDetail)
		{
			int count = GetTried(course, member, examScheduleRegistrationDetail);
			return membershipStatusRepository.Get((MembershipStatu x) => x.Count == count).FirstOrDefault().Name;
		}

		public int GetTried(int course, string member, ExamScheduleRegistrationDetail examScheduleRegistrationDetail)
		{
			IAICertification.Models.ExamScheduleRegistration examScheduleRegistration = examScheduleRegistrationDetail.ExamScheduleRegistration;
			int cId = courseRepository.Find(course).CertificationId;
			CertificationMember cm = (from x in certificationRepository.GetMembers((CertificationMember x) => x.MemberId == member && x.CertificationId == cId)
									  where examScheduleRegistration.Date >= x.Date && examScheduleRegistration.Date <= x.Date.AddYears(x.Certification.Duration)
									  select x).LastOrDefault();
			return (from x in examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleRegistration.MemberId == member)
					where x.ExamScheduleLocation.ExamSchedule.CourseId == course && x.ExamScheduleRegistration.Date >= cm.Date && x.ExamScheduleRegistration.Date <= cm.Date.AddYears(cm.Certification.Duration) && x.ExamScheduleVerifications.Count() > 0 && x.ExamScheduleVerifications.OrderByDescending((ExamScheduleVerification z) => z.Date).FirstOrDefault().Approved == 1
					select x).ToList().FindIndex((ExamScheduleRegistrationDetail x) => x.Id == examScheduleRegistrationDetail.Id);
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