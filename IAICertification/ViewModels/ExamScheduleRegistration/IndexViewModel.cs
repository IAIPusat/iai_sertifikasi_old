using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.WebServices;

namespace IAICertification.ViewModels.ExamScheduleRegistration
{

	public class IndexViewModel
	{
		private ExamScheduleRegistrationRepository examScheduleRegistrationRepository;

		private MembershipStatusRepository membershipStatusRepository;

		private PaymentWebService paymentWebService;

		private CertificationRepository certificationRepository;

		private ExamScheduleRepository examScheduleRepository;

		private CourseRepository courseRepository;

		private List<PaymentStatus> paymentStatuses;

		public HttpRequestBase Request { get; set; }

		public IAICertification.Models.Member Member { get; set; }

		public string ExamMemberId { get; set; }

		public List<IAICertification.Models.Certification> Certifications { get; set; }

		public List<IAICertification.Models.Period> Periods { get; set; }

		public Dictionary<string, string> Dates { get; set; }

		public Dictionary<string, string> Times { get; set; }

		public List<WebServiceRegion> Regions { get; set; }

		public List<Location> Locations { get; set; }

		public Dictionary<int, string> Statuses { get; set; }

		public List<ExamScheduleRegistrationDetail> ExamScheduleRegistrations { get; set; }

		public IndexViewModel()
		{
			examScheduleRegistrationRepository = ExamScheduleRegistrationRepository.GetInstance();
			membershipStatusRepository = MembershipStatusRepository.GetInstance();
			paymentWebService = PaymentWebService.GetInstance();
			certificationRepository = CertificationRepository.GetInstance();
			examScheduleRepository = ExamScheduleRepository.GetInstance();
			courseRepository = CourseRepository.GetInstance();
			paymentStatuses = new List<PaymentStatus>();
		}

		public int GetTried(int course, string member, ExamScheduleRegistrationDetail examScheduleRegistrationDetail)
		{
			IAICertification.Models.ExamScheduleRegistration examScheduleRegistration = examScheduleRegistrationDetail.ExamScheduleRegistration;
			int cId = courseRepository.Find(course).CertificationId;
			CertificationMember cm = (from x in certificationRepository.GetMembers((CertificationMember x) => x.MemberId == member && x.CertificationId == cId)
									  where examScheduleRegistration.Date >= x.Date && examScheduleRegistration.Date <= x.Date.AddYears(x.Certification.Duration)
									  select x).LastOrDefault();
			return (from x in examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleRegistration.MemberId == member)
					where GetExamScheduleLocation(x.ExamScheduleLocationId).ExamSchedule.CourseId == course && x.ExamScheduleRegistration.Date >= cm.Date && x.ExamScheduleRegistration.Date <= cm.Date.AddYears(cm.Certification.Duration) && x.ExamScheduleVerifications.Count() > 0 && x.ExamScheduleVerifications.OrderByDescending((ExamScheduleVerification z) => z.Date).FirstOrDefault().Approved == 1
					select x).ToList().FindIndex((ExamScheduleRegistrationDetail x) => x.Id == examScheduleRegistrationDetail.Id);
		}

		public async Task GetPaymentStatus(List<ExamScheduleRegistrationDetail> details)
		{
			if (details.Count() <= 0)
			{
				paymentStatuses = new List<PaymentStatus>();
				return;
			}
			List<string> ids = new List<string>();
			foreach (ExamScheduleRegistrationDetail item in details)
			{
				int certificationId = item.ExamScheduleLocation.ExamSchedule.Course.CertificationId;
				string memberid = item.ExamScheduleRegistration.MemberId;
				CertificationMember i = (from x in certificationRepository.GetMembers((CertificationMember x) => x.CertificationId == certificationId && x.MemberId == memberid)
										 where item.ExamScheduleRegistration.Date >= x.Date && item.ExamScheduleRegistration.Date <= x.Date.AddYears(x.Certification.Duration)
										 select x).LastOrDefault();
				string kode = ((i == null) ? "" : i.ExamMemberId);
				string[] codes = kode.Split('/');
				string noTrans = codes[0] + "-" + item.ExamScheduleRegistration.Date.Date.Month + "/" + item.ExamScheduleRegistration.Date.Date.Year + "/" + item.ExamScheduleRegistration.Id;
				ids.Add(noTrans);
			}
			IndexViewModel indexViewModel = this;
			_ = indexViewModel.paymentStatuses;
			indexViewModel.paymentStatuses = await paymentWebService.GetPaymentStatus(Request, ids);
		}

		public string GetPaymentStatusById(ExamScheduleRegistrationDetail esrd)
		{
			int certificationId = esrd.ExamScheduleLocation.ExamSchedule.Course.CertificationId;
			string memberid = esrd.ExamScheduleRegistration.MemberId;
			CertificationMember i = (from x in certificationRepository.GetMembers((CertificationMember x) => x.CertificationId == certificationId && x.MemberId == memberid)
									 where esrd.ExamScheduleRegistration.Date >= x.Date && esrd.ExamScheduleRegistration.Date <= x.Date.AddYears(x.Certification.Duration)
									 select x).LastOrDefault();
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

		public string GetPaymentCode(ExamScheduleRegistrationDetail esrd)
		{
			int certificationId = esrd.ExamScheduleLocation.ExamSchedule.Course.CertificationId;
			string memberid = esrd.ExamScheduleRegistration.MemberId;
			CertificationMember i = (from x in certificationRepository.GetMembers((CertificationMember x) => x.CertificationId == certificationId && x.MemberId == memberid)
									 where esrd.ExamScheduleRegistration.Date >= x.Date && esrd.ExamScheduleRegistration.Date <= x.Date.AddYears(x.Certification.Duration)
									 select x).LastOrDefault();
			string kode = ((i == null) ? "" : i.ExamMemberId);
			string[] codes = kode.Split('/');
			return codes[0] + "-" + esrd.ExamScheduleRegistration.Date.Date.Month + "/" + esrd.ExamScheduleRegistration.Date.Date.Year + "/" + esrd.ExamScheduleRegistration.Id;
		}

		public string GetMembershipStatus(int count)
		{
			return membershipStatusRepository.Get((MembershipStatu x) => x.Count == count).FirstOrDefault().Name;
		}

		public string GetStatus(int course, string member, ExamScheduleRegistrationDetail examScheduleRegistrationDetail)
		{
			int count = GetTried(course, member, examScheduleRegistrationDetail);
			return membershipStatusRepository.FirstOrDefault((MembershipStatu x) => x.Count == count).Name;
		}

		public int GetVerified(int id)
		{
			List<ExamScheduleVerification> verif = (from x in examScheduleRegistrationRepository.GetVerifications((ExamScheduleVerification x) => x.ExamScheduleRegistrationDetails.Where((ExamScheduleRegistrationDetail y) => y.Id == id).Count() > 0)
													orderby x.Date descending
													select x).ToList();
			if (verif.Count() != 0)
			{
				return verif.FirstOrDefault().Approved;
			}
			return 0;
		}

		public string GetRegion(int region)
		{
			return Regions.Where((WebServiceRegion x) => x.Id == region).FirstOrDefault().Name;
		}

		public ExamScheduleLocation GetExamScheduleLocation(int id)
		{
			return examScheduleRepository.GetLocations((ExamScheduleLocation x) => x.Id == id).FirstOrDefault();
		}
	}
}