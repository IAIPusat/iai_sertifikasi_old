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

	public class DetailViewModel
	{
		private ExamScheduleRegistrationRepository examScheduleRegistrationRepository;

		private MembershipTypeRepository membershipTypeRepository;

		private CourseRepository courseRepository;

		private CertificationRepository certificationRepository;

		private MembershipStatusRepository membershipStatusRepository;

		private CostRepository costRepository;

		private PacketCostRepository packetCostRepository;

		private ExamScheduleRepository examScheduleRepository;

		private List<PaymentStatus> paymentStatuses;

		private PaymentWebService paymentWebService;

		public IAICertification.Models.Member Member { get; set; }

		public List<WebServiceRegion> Regions { get; set; }

		public IAICertification.Models.ExamScheduleRegistration Registration { get; set; }

		public string ExamMemberId { get; set; }

		public HttpRequestBase Request { get; set; }

		public DetailViewModel()
		{
			examScheduleRegistrationRepository = ExamScheduleRegistrationRepository.GetInstance();
			membershipTypeRepository = MembershipTypeRepository.GetInstance();
			courseRepository = CourseRepository.GetInstance();
			certificationRepository = CertificationRepository.GetInstance();
			membershipStatusRepository = MembershipStatusRepository.GetInstance();
			costRepository = CostRepository.GetInstance();
			packetCostRepository = PacketCostRepository.GetInstance();
			examScheduleRepository = ExamScheduleRepository.GetInstance();
			paymentStatuses = new List<PaymentStatus>();
			paymentWebService = PaymentWebService.GetInstance();
		}

		public int GetTried(int course, string member, int id)
		{
			int cId = courseRepository.Find(course).CertificationId;
			CertificationMember cm = certificationRepository.GetMembers((CertificationMember x) => x.MemberId == member && x.CertificationId == cId).LastOrDefault();
			return (from x in examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleRegistration.MemberId == member && x.ExamScheduleRegistrationId != id)
					where GetExamScheduleLocation(x.ExamScheduleLocationId).ExamSchedule.CourseId == course && x.ExamScheduleRegistration.Date >= cm.Date && x.ExamScheduleRegistration.Date <= cm.Date.AddYears(cm.Certification.Duration) && x.ExamScheduleVerifications.Count() > 0 && x.ExamScheduleVerifications.OrderByDescending((ExamScheduleVerification z) => z.Date).FirstOrDefault().Approved == 1
					select x).Count();
		}

		public string GetStatus(int course, string member, int id)
		{
			int count = GetTried(course, member, id);
			return membershipStatusRepository.Get((MembershipStatu x) => x.Count == count).FirstOrDefault().Name;
		}

		public string GetRegion(int region)
		{
			return Regions.Where((WebServiceRegion x) => x.Id == region).FirstOrDefault().Name;
		}

		public ExamScheduleLocation GetExamScheduleLocation(int id)
		{
			return examScheduleRepository.GetLocations((ExamScheduleLocation x) => x.Id == id).FirstOrDefault();
		}

		public int GetPrice(int membershipType, int course, string member, int id)
		{
			DateTime now = DateTime.Now.Date;
			IAICertification.Models.Cost cost = (from x in costRepository.Get((IAICertification.Models.Cost x) => x.CourseId == course && x.MembershipTypeId == membershipType && x.PacketCost.ValidFrom <= now && (x.PacketCost.ValidTo == null || x.PacketCost.ValidTo >= now))
												 where x.MembershipStatu.Count == GetTried(course, member, id)
												 select x).FirstOrDefault();
			if (cost != null)
			{
				return (int)cost.Amount;
			}
			return 0;
		}

		public decimal GetPacketPrice(int certification, int membershipType, string memberId, int id)
		{
			IAICertification.Models.ExamScheduleRegistration examScheduleRegistration = examScheduleRegistrationRepository.Get((IAICertification.Models.ExamScheduleRegistration x) => x.MemberId == memberId && x.Id != id && x.MembershipTypeId == membershipType && x.ExamScheduleRegistrationDetails.Where((ExamScheduleRegistrationDetail y) => y.ExamScheduleLocation.ExamSchedule.Course.CertificationId == certification).Count() > 0 && x.PacketPayment == (int?)1).LastOrDefault();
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
			return packetCostRepository.GetDetail((PacketCostDetail x) => x.PacketCost.CertificationId == certification && x.MembershipTypeId == membershipType && x.PacketCost.ValidFrom <= now && (x.PacketCost.ValidTo == null || x.PacketCost.ValidTo >= now)).FirstOrDefault()?.Amount ?? 0m;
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

		public bool IsPacket(string member, int certification, int membershipType, int course, int id)
		{
			IAICertification.Models.Certification c = certificationRepository.Find(certification) ?? new IAICertification.Models.Certification
			{
				Duration = -1
			};
			ExamScheduleRegistrationDetail detail = examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleRegistration.MemberId == member && x.ExamScheduleRegistrationId != id && x.ExamScheduleRegistration.PacketPayment != null && x.ExamScheduleLocation.ExamSchedule.Course.CertificationId == certification).LastOrDefault();
			IAICertification.Models.MembershipType type = membershipTypeRepository.Find(membershipType);
			return (detail == null || (detail != null && detail.ExamScheduleRegistration.Date.Date.AddYears(c.Duration) >= DateTime.Now.Date)) && type != null && type.CertificationMembershipTypes.Where((CertificationMembershipType y) => y.CertificationId == certification && y.Packet == 1).Count() > 0 && (course <= 0 || GetTried(course, member, id) == 0);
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
			DetailViewModel detailViewModel = this;
			_ = detailViewModel.paymentStatuses;
			detailViewModel.paymentStatuses = await paymentWebService.GetPaymentStatus(Request, ids);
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
	}
}