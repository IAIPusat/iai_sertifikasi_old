using System.Collections.Generic;
using System.Linq;
using IAICertification.Extensions;
using IAICertification.Models;
using IAICertification.Repositories;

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

		public List<IAICertification.Models.Certification> Certifications { get; set; }

		public List<CertificationMember> CertificationMembers { get; set; }

		public List<IAICertification.Models.Period> Periods { get; set; }

		public List<ExamScheduleRegistrationDetail> ExamScheduleRegistrationDetails { get; set; }

		public string MemberId { get; set; }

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

		public string GetStatus(int scheduleId, string memberId)
		{
			return IsPass(scheduleId, memberId);
		}

		public string GetCertificationStatus(int certification)
		{
			List<Course> courses = certificationRepository.Find(certification).Courses.ToList();
			using (List<Course>.Enumerator enumerator = courses.GetEnumerator())
			{
				if (enumerator.MoveNext())
				{
					Course item = enumerator.Current;
					int passCount = (from x in examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleLocation.ExamSchedule.CourseId == item.Id && x.ExamScheduleRegistration.MemberId == MemberId)
									 where IsPass(x.ExamScheduleLocation.ExamScheduleId, MemberId) == "Lulus"
									 where x.Yudisiums.Count() > 0 && x.Yudisiums.OrderByDescending((Yudisium y) => y.Date).FirstOrDefault().Approved == 1
									 select x.ExamScheduleLocation.ExamSchedule.CourseId).Distinct().ToList().Count();
					return (passCount >= courses.Count()) ? Enums.GraduationStatus.Lulus.ToString() : Enums.GraduationStatus.Belum_Lulus.ToString().Replace("_", " ");
				}
			}
			return "";
		}

		public string GetCertificationDate(int certification)
		{
			List<Course> courses = certificationRepository.Find(certification).Courses.ToList();
			using (List<Course>.Enumerator enumerator = courses.GetEnumerator())
			{
				if (enumerator.MoveNext())
				{
					Course item = enumerator.Current;
					List<ExamScheduleRegistrationDetail> detail = (from x in examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleLocation.ExamSchedule.CourseId == item.Id && x.ExamScheduleRegistration.MemberId == MemberId)
																   where IsPass(x.ExamScheduleLocation.ExamScheduleId, MemberId) == "Lulus"
																   where x.Yudisiums.Count() > 0 && x.Yudisiums.OrderByDescending((Yudisium y) => y.Date).FirstOrDefault().Approved == 1
																   select x).ToList();
					int passCount = detail.Select((ExamScheduleRegistrationDetail x) => x.ExamScheduleLocation.ExamSchedule.CourseId).Distinct().ToList()
						.Count();
					return (passCount >= courses.Count()) ? (from x in detail.SelectMany((ExamScheduleRegistrationDetail x) => x.Yudisiums)
															 orderby x.Date descending
															 select x).FirstOrDefault().Date.ToString("dd MMMM yyyy") : "";
				}
			}
			return "";
		}

		public bool CertificationHasCertificate(int certification)
		{
			IAICertification.Models.Certification cert = certificationRepository.Find(certification);
			if (cert != null && cert.CertificateTemplate != null)
			{
				return cert.CertificateTemplate != "";
			}
			return false;
		}
	}
}