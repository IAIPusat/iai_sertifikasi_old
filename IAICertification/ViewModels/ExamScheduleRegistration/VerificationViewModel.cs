using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.WebServices;

namespace IAICertification.ViewModels.ExamScheduleRegistration
{
	public class MembershipMemberRow
	{
		public string EmailIAI { get; set; }
		public string MemberId { get; set; }
		public string Name { get; set; }
	}

	public class VerificationViewModel
	{
		private class AttemptSnapshot
		{
			public int Id { get; set; }
			public DateTime RegistrationDate { get; set; }
			public int? LatestApproved { get; set; }
		}

		private class CertificationWindow
		{
			public DateTime Date { get; set; }
			public int Duration { get; set; }
		}

		private readonly Dictionary<string, List<AttemptSnapshot>> attemptCache = new Dictionary<string, List<AttemptSnapshot>>();
		private readonly Dictionary<string, List<CertificationWindow>> certificationWindowCache = new Dictionary<string, List<CertificationWindow>>();
		private readonly Dictionary<int, int> courseCertificationCache = new Dictionary<int, int>();
		private readonly Dictionary<string, string> documentStatusCache = new Dictionary<string, string>();
		private Dictionary<int, string> membershipStatusCache;
		private readonly Dictionary<int, int> documentTypeCountCache = new Dictionary<int, int>();
		private ExamScheduleRegistrationRepository examScheduleRegistrationRepository;

		private MembershipStatusRepository membershipStatusRepository;

		private MemberWebService memberWebService;

		private PaymentWebService paymentWebService;

		private ExamScheduleRepository examScheduleRepository;

		private CertificationRepository certificationRepository;

		private CourseRepository courseRepository;

		public HttpRequestBase Request;

		public List<IAICertification.Models.Member> Members { get; set; }

		public string ExamMemberId { get; set; }

		public List<IAICertification.Models.Certification> Certifications { get; set; }

		public List<IAICertification.Models.Period> Periods { get; set; }

		public List<Course> Courses { get; set; }

		public Dictionary<int, string> Statuses { get; set; }

		public List<ExamScheduleRegistrationDetail> ExamScheduleRegistrations { get; set; }

		public List<PaymentStatus> paymentStatuses { get; set; }

		public List<CertificationMember> CertificationMemberLookup { get; set; }

		public int TotalCount { get; set; }

		public int CurrentPage { get; set; }

		public VerificationViewModel()
		{
			examScheduleRegistrationRepository = ExamScheduleRegistrationRepository.GetInstance();
			membershipStatusRepository = MembershipStatusRepository.GetInstance();
			memberWebService = MemberWebService.GetInstance();
			paymentWebService = PaymentWebService.GetInstance();
			examScheduleRepository = ExamScheduleRepository.GetInstance();
			certificationRepository = CertificationRepository.GetInstance();
			courseRepository = CourseRepository.GetInstance();
		}

		public int GetTried(int id, int course, string member, IAICertification.Models.ExamScheduleRegistration examScheduleRegistration)
		{
			string cacheKey = member + "|" + course;
			if (!courseCertificationCache.ContainsKey(course))
				courseCertificationCache[course] = courseRepository.Find(course).CertificationId;
			int certificationId = courseCertificationCache[course];
			if (!certificationWindowCache.ContainsKey(cacheKey))
				certificationWindowCache[cacheKey] = DatabaseRepository.GetInstance().CertificationMembers.AsNoTracking()
					.Where(x => x.MemberId == member && x.CertificationId == certificationId)
					.Select(x => new CertificationWindow { Date = x.Date, Duration = x.Certification.Duration })
					.ToList();
			CertificationWindow window = certificationWindowCache[cacheKey]
				.Where(x => examScheduleRegistration.Date >= x.Date && examScheduleRegistration.Date <= x.Date.AddYears(x.Duration))
				.OrderByDescending(x => x.Date).FirstOrDefault();
			if (window == null) return 0;

			if (!attemptCache.ContainsKey(cacheKey))
				attemptCache[cacheKey] = DatabaseRepository.GetInstance().ExamScheduleRegistrationDetails.AsNoTracking()
					.Where(x => x.ExamScheduleRegistration.MemberId == member && x.ExamScheduleLocation.ExamSchedule.CourseId == course)
					.Select(x => new AttemptSnapshot
					{
						Id = x.Id,
						RegistrationDate = x.ExamScheduleRegistration.Date,
						LatestApproved = x.ExamScheduleVerifications.OrderByDescending(y => y.Date).Select(y => (int?)y.Approved).FirstOrDefault()
					})
					.ToList();
			DateTime windowEnd = window.Date.AddYears(window.Duration);
			List<AttemptSnapshot> approvedAttempts = attemptCache[cacheKey]
				.Where(x => x.RegistrationDate >= window.Date && x.RegistrationDate <= windowEnd && x.LatestApproved == 1)
				.OrderBy(x => x.Id).ToList();
			return approvedAttempts.FindIndex(x => x.Id == id);
		}

		public void PreloadPageData(List<ExamScheduleRegistrationDetail> details)
		{
			if (details == null || details.Count == 0) return;

			var db = DatabaseRepository.GetInstance();
			var memberIds = details.Select(x => x.ExamScheduleRegistration.MemberId).Distinct().ToList();
			var courseIds = details.Select(x => x.ExamScheduleLocation.ExamSchedule.CourseId).Distinct().ToList();
			var certificationIdsByCourse = db.Courses.AsNoTracking()
				.Where(x => courseIds.Contains(x.Id))
				.Select(x => new { x.Id, x.CertificationId })
				.ToList()
				.ToDictionary(x => x.Id, x => x.CertificationId);
			foreach (var course in certificationIdsByCourse)
				courseCertificationCache[course.Key] = course.Value;

			var certificationIds = certificationIdsByCourse.Values.Distinct().ToList();
			var pagePairs = details.Select(x => new
			{
				MemberId = x.ExamScheduleRegistration.MemberId,
				CourseId = x.ExamScheduleLocation.ExamSchedule.CourseId,
				CertificationId = certificationIdsByCourse[x.ExamScheduleLocation.ExamSchedule.CourseId]
			}).Distinct().ToList();

			var windows = db.CertificationMembers.AsNoTracking()
				.Where(x => memberIds.Contains(x.MemberId) && certificationIds.Contains(x.CertificationId))
				.Select(x => new { x.MemberId, x.CertificationId, x.Date, Duration = x.Certification.Duration })
				.ToList();
			foreach (var pair in pagePairs)
			{
				string key = pair.MemberId + "|" + pair.CourseId;
				certificationWindowCache[key] = windows
					.Where(x => x.MemberId == pair.MemberId && x.CertificationId == pair.CertificationId)
					.Select(x => new CertificationWindow { Date = x.Date, Duration = x.Duration })
					.ToList();
			}

			var attempts = db.ExamScheduleRegistrationDetails.AsNoTracking()
				.Where(x => memberIds.Contains(x.ExamScheduleRegistration.MemberId)
					&& courseIds.Contains(x.ExamScheduleLocation.ExamSchedule.CourseId))
				.Select(x => new
				{
					x.Id,
					MemberId = x.ExamScheduleRegistration.MemberId,
					CourseId = x.ExamScheduleLocation.ExamSchedule.CourseId,
					RegistrationDate = x.ExamScheduleRegistration.Date,
					LatestApproved = x.ExamScheduleVerifications.OrderByDescending(y => y.Date)
						.Select(y => (int?)y.Approved).FirstOrDefault()
				})
				.ToList();
			foreach (var pair in pagePairs)
			{
				string key = pair.MemberId + "|" + pair.CourseId;
				attemptCache[key] = attempts
					.Where(x => x.MemberId == pair.MemberId && x.CourseId == pair.CourseId)
					.Select(x => new AttemptSnapshot { Id = x.Id, RegistrationDate = x.RegistrationDate, LatestApproved = x.LatestApproved })
					.ToList();
			}

			var documentTypeCounts = db.DocumentTypes.AsNoTracking()
				.SelectMany(x => x.Certifications.Select(c => c.Id))
				.Where(id => certificationIds.Contains(id))
				.GroupBy(id => id)
				.Select(group => new { CertificationId = group.Key, Count = group.Count() })
				.ToList();
			foreach (int certificationId in certificationIds)
				documentTypeCountCache[certificationId] = 0;
			foreach (var count in documentTypeCounts)
				documentTypeCountCache[count.CertificationId] = count.Count;

			var documentStates = db.Documents.AsNoTracking()
				.Where(x => memberIds.Contains(x.MemberId) && x.CertificationId.HasValue
					&& certificationIds.Contains(x.CertificationId.Value))
				.Select(x => new
				{
					x.MemberId,
					x.CertificationId,
					Verified = x.DocumentVerifications.Any(),
					LatestApproved = x.DocumentVerifications.OrderByDescending(y => y.Date)
						.Select(y => (int?)y.Approved).FirstOrDefault()
				})
				.ToList();
			foreach (var pair in pagePairs)
			{
				var states = documentStates.Where(x => x.MemberId == pair.MemberId && x.CertificationId == pair.CertificationId).ToList();
				int all = documentTypeCountCache[pair.CertificationId];
				int verified = states.Count(x => x.Verified);
				int approved = states.Count(x => x.LatestApproved == 1);
				string status = all > states.Count() ? "Belum Lengkap"
					: all > verified ? "Belum Diverifikasi"
					: all > approved ? "Ditolak" : "Diterima";
				documentStatusCache[pair.CertificationId + "|" + pair.MemberId] = status;
			}
		}

		public async Task<int> GetPaymentStatus(List<ExamScheduleRegistrationDetail> details)
		{
			if (details.Count() <= 0)
			{
				paymentStatuses = new List<PaymentStatus>();
			}
			else
			{
				List<string> ids = new List<string>();
				foreach (ExamScheduleRegistrationDetail item in details)
				{
					int certificationId = item.ExamScheduleLocation.ExamSchedule.Course.CertificationId;
					string memberid = item.ExamScheduleRegistration.MemberId;
							CertificationMember i = FindCertificationMember(certificationId, memberid, item.ExamScheduleRegistration.Date);
					string kode = ((i == null) ? "" : i.ExamMemberId);
					string[] codes = kode.Split('/');
					string noTrans = codes[0] + "-" + item.ExamScheduleRegistration.Date.Date.Month + "/" + item.ExamScheduleRegistration.Date.Date.Year + "/" + item.ExamScheduleRegistration.Id;
					ids.Add(noTrans);
				}
				paymentStatuses = await paymentWebService.GetPaymentStatus(Request, ids);
			}
			return 0;
		}

		public string GetPaymentStatusById(ExamScheduleRegistrationDetail esrd)
		{
			int certificationId = esrd.ExamScheduleLocation.ExamSchedule.Course.CertificationId;
			string memberid = esrd.ExamScheduleRegistration.MemberId;
			CertificationMember i = FindCertificationMember(certificationId, memberid, esrd.ExamScheduleRegistration.Date);
			string kode = ((i == null) ? "" : i.ExamMemberId);
			string[] codes = kode.Split('/');
			string noTrans = codes[0] + "-" + esrd.ExamScheduleRegistration.Date.Date.Month + "/" + esrd.ExamScheduleRegistration.Date.Date.Year + "/" + esrd.ExamScheduleRegistration.Id;
			try
			{
				return paymentStatuses.Where((PaymentStatus x) => x.Code == noTrans).FirstOrDefault().Status;
			}
			catch (Exception)
			{
				return "-";
			}
		}

		public string GetExamMemberId(ExamScheduleRegistrationDetail esrd)
		{
			CertificationMember member = FindCertificationMember(
				esrd.ExamScheduleLocation.ExamSchedule.Course.CertificationId,
				esrd.ExamScheduleRegistration.MemberId,
				esrd.ExamScheduleRegistration.Date);
			return member == null || string.IsNullOrWhiteSpace(member.ExamMemberId) ? "-" : member.ExamMemberId;
		}

		private CertificationMember FindCertificationMember(int certificationId, string memberId, DateTime registrationDate)
		{
			IEnumerable<CertificationMember> members = CertificationMemberLookup ?? certificationRepository.GetMembers(x => x.CertificationId == certificationId && x.MemberId == memberId);
			return members.Where(x => x.CertificationId == certificationId && x.MemberId == memberId
				&& registrationDate >= x.Date && registrationDate <= x.Date.AddYears(x.Certification.Duration))
				.OrderByDescending(x => x.Date).FirstOrDefault();
		}

		public ExamScheduleLocation GetExamScheduleLocation(int id)
		{
			return examScheduleRepository.GetLocations((ExamScheduleLocation x) => x.Id == id).FirstOrDefault();
		}

		public string GetStatus(int count, string member)
		{
			if (membershipStatusCache == null)
				membershipStatusCache = membershipStatusRepository.Get().GroupBy(x => x.Count).ToDictionary(x => x.Key, x => x.First().Name);
			return membershipStatusCache.ContainsKey(count) ? membershipStatusCache[count] : "";
		}

		public string GetDocumentStatus(int certification, string member)
		{
			string cacheKey = certification + "|" + member;
			if (documentStatusCache.ContainsKey(cacheKey)) return documentStatusCache[cacheKey];
			var db = DatabaseRepository.GetInstance();
			if (!documentTypeCountCache.ContainsKey(certification))
				documentTypeCountCache[certification] = db.DocumentTypes.Count(x => x.Certifications.Any(y => y.Id == certification));
			int all = documentTypeCountCache[certification];
			var documentStates = db.Documents.AsNoTracking()
				.Where(x => x.CertificationId == certification && x.MemberId == member)
				.Select(x => new
				{
					Verified = x.DocumentVerifications.Any(),
					LatestApproved = x.DocumentVerifications.OrderByDescending(y => y.Date).Select(y => (int?)y.Approved).FirstOrDefault()
				}).ToList();
			int uploaded = documentStates.Count;
			int verified = documentStates.Count(x => x.Verified);
			int approved = documentStates.Count(x => x.LatestApproved == 1);
			string result;
			if (all > uploaded)
			{
				result = "Belum Lengkap";
			}
			else if (all > verified)
			{
				result = "Belum Diverifikasi";
			}
			else if (all > approved)
			{
				result = "Ditolak";
			}
			else
			{
				result = "Diterima";
			}
			documentStatusCache[cacheKey] = result;
			return result;
		}

		public IAICertification.Models.Member GetMember(string email)
		{
			return (Members ?? new List<IAICertification.Models.Member>()).FirstOrDefault((IAICertification.Models.Member x) => x.EmailIAI == email)
				?? new IAICertification.Models.Member { Id = email, EmailIAI = email };
		}

		public async Task<IAICertification.Models.Member> GetMemberIn(string email)
		{
			return await memberWebService.GetMember(Request, email);
		}
	}
}
