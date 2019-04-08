using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.WebServices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;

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

            // Jika berdasarkan membershiptype
            //return examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == member
            //        && x.ExamScheduleRegistration.MembershipTypeId == membershipTypeId && x.ExamScheduleRegistrationId != id)
            //    .Where(x => GetExamScheduleLocation(x.ExamScheduleLocationId).ExamSchedule.CourseId == course)
            //    .Count();

            // jika berdasarkan masa berlaku sertifikasi
            int cId = courseRepository.Find(course).CertificationId;
            CertificationMember cm = certificationRepository.GetMembers(x => x.MemberId == member && x.CertificationId == cId).LastOrDefault();

            return examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == member && x.ExamScheduleRegistrationId != id)
                .Where(x => GetExamScheduleLocation(x.ExamScheduleLocationId).ExamSchedule.CourseId == course
                    && x.ExamScheduleRegistration.Date >= cm.Date)
                .Count();

            // jika keduanya
            //int cId = courseRepository.Find(course).CertificationId;
            //CertificationMember cm = certificationRepository.GetMembers(x => x.MemberId == member && x.CertificationId == cId).LastOrDefault();

            //return examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == member
            //        && x.ExamScheduleRegistration.MembershipTypeId == membershipTypeId && x.ExamScheduleRegistrationId != id)
            //    .Where(x => GetExamScheduleLocation(x.ExamScheduleLocationId).ExamSchedule.CourseId == course
            //        && x.ExamScheduleRegistration.Date >= cm.Date)
            //    .Count();

            // default
            //return examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == member
            //        && x.ExamScheduleRegistrationId != id)
            //    .Where(x => GetExamScheduleLocation(x.ExamScheduleLocationId).ExamSchedule.CourseId == course)
            //    .Count();
        }

        public string GetStatus(int course, string member, int id)
        {
            var count = GetTried(course, member, id);

            return membershipStatusRepository.Get(x => x.Count == count).FirstOrDefault().Name;
        }

        public string GetRegion(int region)
        {
            return this.Regions.Where(x => x.Id == region).FirstOrDefault().Name;
        }

        public ExamScheduleLocation GetExamScheduleLocation(int id)
        {
            return examScheduleRepository.GetLocations(x => x.Id == id).FirstOrDefault();
        }

        public int GetPrice(int membershipType, int course, string member, int id)
        {
            DateTime now = DateTime.Now.Date;

            Models.Cost cost = costRepository.Get(x => x.CourseId == course 
                    && x.MembershipTypeId == membershipType
                    && x.PacketCost.ValidFrom <= now 
                    && (x.PacketCost.ValidTo == null || x.PacketCost.ValidTo >= now))
                .Where(x => x.MembershipStatu.Count == GetTried(course, member, id))
                .FirstOrDefault();

            return cost == null ? 0 : (int)cost.Amount;
        }


        public decimal GetPacketPrice(int certification, int membershipType, string memberId, int id)
        {
            Models.ExamScheduleRegistration examScheduleRegistration = examScheduleRegistrationRepository.Get(x => x.MemberId == memberId
                    && x.Id != id
                    && x.MembershipTypeId == membershipType
                    && x.ExamScheduleRegistrationDetails.Where(y => y.ExamScheduleLocation.ExamSchedule.Course.CertificationId == certification).Count() > 0
                    && x.PacketPayment == 1)
                    .LastOrDefault();

            if (examScheduleRegistration != null) {
                DateTime date = examScheduleRegistration.Date;

                Models.Certification c = certificationRepository.Find(certification);

                date = date.AddYears(c.Duration);

                if (date >= DateTime.Now.Date)
                {
                    return 0;
                }
            }

            DateTime now = DateTime.Now.Date;

            PacketCostDetail cost = packetCostRepository.GetDetail(x => x.PacketCost.CertificationId == certification
                                            && x.MembershipTypeId == membershipType
                                            && x.PacketCost.ValidFrom <= now
                                            && (x.PacketCost.ValidTo == null || x.PacketCost.ValidTo >= now)).FirstOrDefault();

            return (cost == null ? 0 : cost.Amount);
        }

        public string GetPaymentCode(ExamScheduleRegistrationDetail esrd)
        {
            int certificationId = esrd.ExamScheduleLocation.ExamSchedule.Course.CertificationId;
            string memberid = esrd.ExamScheduleRegistration.MemberId;

            CertificationMember m = certificationRepository.GetMembers(x => x.CertificationId == certificationId && x.MemberId == memberid)
                .Where(x => esrd.ExamScheduleRegistration.Date >= x.Date
                    && esrd.ExamScheduleRegistration.Date <= x.Date.AddYears(x.Certification.Duration)
                )
                .LastOrDefault();
            string kode = m == null ? "" : m.ExamMemberId;

            string[] codes = kode.Split('/');
            string noTrans = codes[0] + "-" + esrd.ExamScheduleRegistration.Date.Date.Month + "/" + esrd.ExamScheduleRegistration.Date.Date.Year + "/" + esrd.ExamScheduleRegistration.Id;

            return noTrans;
        }

        public bool IsPacket(string member, int certification, int membershipType, int course, int id)
        {
            Models.Certification c = certificationRepository.Find(certification) ?? new Models.Certification
            {
                Duration = -1
            };

            ExamScheduleRegistrationDetail detail = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == member
                            && x.ExamScheduleRegistrationId != id
                            && x.ExamScheduleRegistration.PacketPayment != null
                            && x.ExamScheduleLocation.ExamSchedule.Course.CertificationId == certification)
                        .LastOrDefault();

            Models.MembershipType type = membershipTypeRepository.Find(membershipType);

            bool temp =
                    (detail == null
                    ||
                    (detail != null && detail.ExamScheduleRegistration.Date.Date.AddYears(c.Duration) >= DateTime.Now.Date))
                    &&
                    type != null
                    &&
                    type.CertificationMembershipTypes
                            .Where(y => y.CertificationId == certification && y.Packet == 1).Count() > 0
                    &&
                    (course > 0 ? GetTried(course, member, id) == 0 : true);

            return temp;

            //if (course == 0)
            //{
            //    return examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == member)
            //        .Where(x => GetExamScheduleLocation(x.ExamScheduleLocationId).ExamSchedule.Course.CertificationId == certification)
            //        .Select(x => x.ExamScheduleRegistrationId)
            //        .Distinct()
            //        .Count() == 1 &&
            //        membershipTypeRepository.Find(membershipType) != null &&
            //        membershipTypeRepository.Find(membershipType).CertificationMembershipTypes.Where(y => y.CertificationId == certification && y.Packet == 1).Count() > 0 &&
            //        (course > 0 ? GetTried(course, member) == 1 : true);
            //}
            //else
            //{
            //    return membershipTypeRepository.Find(membershipType).CertificationMembershipTypes.Where(y => y.CertificationId == certification && y.Packet == 1).Count() > 0 &&
            //        (course > 0 ? GetTried(course, member) == 1 : true);
            //}
        }

        public async Task GetPaymentStatus(List<ExamScheduleRegistrationDetail> details)
        {
            if (details.Count() <= 0)
                paymentStatuses = new List<PaymentStatus>();
            else
            {
                List<string> ids = new List<string>();

                foreach (var item in details)
                {
                    int certificationId = item.ExamScheduleLocation.ExamSchedule.Course.CertificationId;
                    string memberid = item.ExamScheduleRegistration.MemberId;

                    CertificationMember m = certificationRepository.GetMembers(x => x.CertificationId == certificationId && x.MemberId == memberid)
                        .Where(x => item.ExamScheduleRegistration.Date >= x.Date
                            && item.ExamScheduleRegistration.Date <= x.Date.AddYears(x.Certification.Duration)
                        )
                        .LastOrDefault();
                    string kode = m == null ? "" : m.ExamMemberId;

                    string[] codes = kode.Split('/');
                    string noTrans = codes[0] + "-" + item.ExamScheduleRegistration.Date.Date.Month + "/" + item.ExamScheduleRegistration.Date.Date.Year + "/" + item.ExamScheduleRegistration.Id;

                    ids.Add(noTrans);
                }

                paymentStatuses = await paymentWebService.GetPaymentStatus(Request, ids);
            }
        }

        public string GetPaymentStatusById(ExamScheduleRegistrationDetail esrd)
        {
            int certificationId = esrd.ExamScheduleLocation.ExamSchedule.Course.CertificationId;
            string memberid = esrd.ExamScheduleRegistration.MemberId;

            CertificationMember m = certificationRepository.GetMembers(x => x.CertificationId == certificationId && x.MemberId == memberid)
                .Where(x => esrd.ExamScheduleRegistration.Date >= x.Date
                    && esrd.ExamScheduleRegistration.Date <= x.Date.AddYears(x.Certification.Duration)
                )
                .LastOrDefault();
            string kode = m == null ? "" : m.ExamMemberId;

            string[] codes = kode.Split('/');
            string noTrans = codes[0] + "-" + esrd.ExamScheduleRegistration.Date.Date.Month + "/" + esrd.ExamScheduleRegistration.Date.Date.Year + "/" + esrd.ExamScheduleRegistration.Id;

            try
            {
                return paymentStatuses.Where(x => x.Code == noTrans).FirstOrDefault().Status;
            }
            catch (Exception e)
            {
                return "-";
            }
        }

        public Models.Member Member { get; set; }

        public List<WebServiceRegion> Regions { get; set; }

        public Models.ExamScheduleRegistration Registration { get; set; }

        public string ExamMemberId { get; set; }

        public HttpRequestBase Request { get; set; }
    }
}