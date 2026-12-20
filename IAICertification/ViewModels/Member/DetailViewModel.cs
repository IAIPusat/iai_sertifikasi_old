using System.Collections.Generic;
using System.Linq;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.WebServices;

namespace IAICertification.ViewModels.Member
{

	public class DetailViewModel
	{
		private MemberWebService memberWebService;

		private ExamCaseRepository examCaseRepository;

		private CaseSettingRepository caseSettingRepository;

		private ExamScoreRepository examScoreRepository;

		private MembershipStatusRepository membershipStatusRepository;

		private ExamScheduleRegistrationRepository examScheduleRegistrationRepository;

		private ExamScheduleRepository examScheduleRepository;

		private CourseRepository courseRepository;

		private CertificationRepository certificationRepository;

		private ExamCorrectorRepository examCorrectorRepository;

		private ExamResultRepository examResultRepository;

		public IAICertification.Models.Member Member { get; set; }

		public List<ExamScheduleRegistrationDetail> ExamScheduleRegistrations { get; set; }

		public DetailViewModel()
		{
			memberWebService = MemberWebService.GetInstance();
			examCaseRepository = ExamCaseRepository.GetInstance();
			caseSettingRepository = CaseSettingRepository.GetInstance();
			examScoreRepository = ExamScoreRepository.GetInstance();
			membershipStatusRepository = MembershipStatusRepository.GetInstance();
			examScheduleRegistrationRepository = ExamScheduleRegistrationRepository.GetInstance();
			examScheduleRepository = ExamScheduleRepository.GetInstance();
			courseRepository = CourseRepository.GetInstance();
			certificationRepository = CertificationRepository.GetInstance();
			examCorrectorRepository = ExamCorrectorRepository.GetInstance();
			examResultRepository = ExamResultRepository.GetInstance();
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

		public string GetScore(int scheduleId, string memberId)
		{
			IAICertification.Models.ExamResult examResult = (from x in examResultRepository.Get((IAICertification.Models.ExamResult x) => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId)
															 orderby x.Id
															 select x).LastOrDefault();
			if (examResult == null)
			{
				return "N/A";
			}
			return examResult.TotalScore.ToString();
		}

		public string IsPass(int scheduleId, string memberId)
		{
			IAICertification.Models.ExamResult examResult = (from x in examResultRepository.Get((IAICertification.Models.ExamResult x) => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId)
															 orderby x.Id
															 select x).LastOrDefault();
			if (examResult == null)
			{
				return "N/A";
			}
			if (examResult.IsPass != 1)
			{
				return "Belum Lulus";
			}
			return "Lulus";
		}

		public string GetGraduationStatus(int scheduleId, string memberId)
		{
			return IsPass(scheduleId, memberId);
		}
	}
}