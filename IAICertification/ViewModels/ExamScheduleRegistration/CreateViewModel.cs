using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web;
using IAICertification.Models;
using IAICertification.Repositories;

namespace IAICertification.ViewModels.ExamScheduleRegistration
{

	public class CreateViewModel
	{
		private ExamScheduleRegistrationRepository examScheduleRegistrationRepository;

		private MembershipTypeRepository membershipTypeRepository;

		private CourseRepository courseRepository;

		private CertificationRepository certificationRepository;

		private MembershipStatusRepository membershipStatusRepository;

		private CostRepository costRepository;

		private PacketCostRepository packetCostRepository;

		private ExamScheduleRepository examScheduleRepository;

		public string MemberId { get; set; }

		public string MemberEmailIAI { get; set; }

		public int MembershipType { get; set; }

		public List<IAICertification.Models.MembershipType> MembershipTypes { get; set; }

		public int Certification { get; set; }

		public List<IAICertification.Models.Certification> Certifications { get; set; }

		public List<IAICertification.Models.Period> Periods { get; set; }

		public List<WebServiceRegion> Regions { get; set; }

		public List<Location> Locations { get; set; }

		public List<IAICertification.Models.DocumentType> Documents { get; set; }

		public List<ExamScheduleLocation> ExamSchedules { get; set; }

		public CreateViewModel()
		{
			examScheduleRegistrationRepository = ExamScheduleRegistrationRepository.GetInstance();
			membershipTypeRepository = MembershipTypeRepository.GetInstance();
			courseRepository = CourseRepository.GetInstance();
			certificationRepository = CertificationRepository.GetInstance();
			membershipStatusRepository = MembershipStatusRepository.GetInstance();
			costRepository = CostRepository.GetInstance();
			packetCostRepository = PacketCostRepository.GetInstance();
			examScheduleRepository = ExamScheduleRepository.GetInstance();
		}

		public int GetTried(int course, string member)
		{
			int cId = courseRepository.Find(course).CertificationId;
			CertificationMember cm = certificationRepository.GetMembers((CertificationMember x) => x.MemberId == member && x.CertificationId == cId).LastOrDefault();
			return (from x in examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleRegistration.MemberId == member)
					where GetExamScheduleLocation(x.ExamScheduleLocationId).ExamSchedule.CourseId == course && x.ExamScheduleRegistration.Date >= cm.Date && x.ExamScheduleRegistration.Date <= cm.Date.AddYears(cm.Certification.Duration) && x.ExamScheduleVerifications.Count() > 0 && x.ExamScheduleVerifications.OrderByDescending((ExamScheduleVerification z) => z.Date).FirstOrDefault().Approved == 1
					select x).Count();
		}

		public string GetStatus(int course, string member)
		{
			int count = GetTried(course, member);
			MembershipStatu status = membershipStatusRepository.FirstOrDefault((MembershipStatu x) => x.Count == count);
			return status == null ? "Status tidak tersedia" : status.Name;
		}

		public Dictionary<int, string> GetStatuses(List<int> courseIds, string member)
		{
			var result = new Dictionary<int, string>();
			if (courseIds == null || courseIds.Count == 0)
				return result;

			var db = DatabaseRepository.GetInstance();
			var courses = db.Courses.AsNoTracking()
				.Where(x => courseIds.Contains(x.Id))
				.Select(x => new { CourseId = x.Id, x.CertificationId, Duration = x.Certification.Duration })
				.ToList();
			var certificationIds = courses.Select(x => x.CertificationId).Distinct().ToList();
			var certificationMembers = db.CertificationMembers.AsNoTracking()
				.Where(x => x.MemberId == member && certificationIds.Contains(x.CertificationId))
				.Select(x => new { x.Id, x.CertificationId, x.Date })
				.ToList()
				.GroupBy(x => x.CertificationId)
				.ToDictionary(x => x.Key, x => x.OrderByDescending(y => y.Id).First());
			var validCourseIds = courses.Where(x => certificationMembers.ContainsKey(x.CertificationId)).Select(x => x.CourseId).ToList();
			var attempts = db.ExamScheduleRegistrationDetails.AsNoTracking()
				.Where(x => x.ExamScheduleRegistration.MemberId == member
					&& validCourseIds.Contains(x.ExamScheduleLocation.ExamSchedule.CourseId)
					&& x.ExamScheduleVerifications.OrderByDescending(v => v.Date).Select(v => (int?)v.Approved).FirstOrDefault() == 1)
				.Select(x => new
				{
					CourseId = x.ExamScheduleLocation.ExamSchedule.CourseId,
					RegistrationDate = x.ExamScheduleRegistration.Date
				}).ToList();
			var statusNames = membershipStatusRepository.Get().ToDictionary(x => x.Count, x => x.Name);

			foreach (var course in courses)
			{
				if (!certificationMembers.TryGetValue(course.CertificationId, out var certificationMember))
				{
					result[course.CourseId] = "Status tidak tersedia";
					continue;
				}
				DateTime validTo = certificationMember.Date.AddYears(course.Duration);
				int count = attempts.Count(x => x.CourseId == course.CourseId
					&& x.RegistrationDate >= certificationMember.Date && x.RegistrationDate <= validTo);
				result[course.CourseId] = statusNames.TryGetValue(count, out var statusName) ? statusName : "Status tidak tersedia";
			}
			return result;
		}

		public decimal GetPrice(int membershipType, int course, string member)
		{
			DateTime now = DateTime.Now.Date;
			return (from x in costRepository.Get((IAICertification.Models.Cost x) => x.CourseId == course && x.MembershipTypeId == membershipType && x.PacketCost.ValidFrom <= now && (x.PacketCost.ValidTo == null || x.PacketCost.ValidTo >= now))
					where x.MembershipStatu.Count == GetTried(course, member)
					select x).FirstOrDefault()?.Amount ?? (-1m);
		}

		public decimal GetPacketPrice(int certification, int membershipType, string memberId)
		{
			IAICertification.Models.ExamScheduleRegistration examScheduleRegistration = examScheduleRegistrationRepository.Get((IAICertification.Models.ExamScheduleRegistration x) => x.MemberId == memberId && x.MembershipTypeId == membershipType && x.ExamScheduleRegistrationDetails.Where((ExamScheduleRegistrationDetail y) => y.ExamScheduleLocation.ExamSchedule.Course.CertificationId == certification).Count() > 0 && x.PacketPayment == (int?)1).LastOrDefault();
			if (examScheduleRegistration != null)
			{
				DateTime date = examScheduleRegistration.Date;
				IAICertification.Models.Certification c = certificationRepository.Find(certification);
				date = date.AddYears(c.Duration);
				if (date >= DateTime.Now.Date)
				{
					return 0m;
				}
			}
			DateTime now = DateTime.Now.Date;
			return packetCostRepository.GetDetail((PacketCostDetail x) => x.PacketCost.CertificationId == certification && x.MembershipTypeId == membershipType && x.PacketCost.ValidFrom <= now && (x.PacketCost.ValidTo == null || x.PacketCost.ValidTo >= now)).FirstOrDefault()?.Amount ?? (-1m);
		}

		public string GetAgreement(int certification)
		{
			string a = certificationRepository.Find(certification).Agreement;
			return HttpUtility.HtmlDecode(a);
		}

		public ExamScheduleLocation GetExamScheduleLocation(int id)
		{
			return examScheduleRepository.GetLocations((ExamScheduleLocation x) => x.Id == id).FirstOrDefault();
		}

		public bool IsPacket(string member, int certification, int membershipType, int course)
		{
			IAICertification.Models.Certification c = certificationRepository.Find(certification) ?? new IAICertification.Models.Certification
			{
				Duration = -1
			};
			ExamScheduleRegistrationDetail detail = examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleRegistration.MemberId == member && x.ExamScheduleRegistration.PacketPayment != null && x.ExamScheduleLocation.ExamSchedule.Course.CertificationId == certification).LastOrDefault();
			IAICertification.Models.MembershipType type = membershipTypeRepository.Find(membershipType);
			return (detail == null || (detail != null && detail.ExamScheduleRegistration.Date.Date.AddYears(c.Duration) >= DateTime.Now.Date)) && type != null && type.CertificationMembershipTypes.Where((CertificationMembershipType y) => y.CertificationId == certification && y.Packet == 1).Count() > 0 && (course <= 0 || GetTried(course, member) == 0);
		}

		public string GetRegion(int region)
		{
			return Regions.Where((WebServiceRegion x) => x.Id == region).FirstOrDefault().Name;
		}
	}
}
