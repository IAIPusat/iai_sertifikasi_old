using IAICertification.Models;
using IAICertification.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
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
        }

        public int GetTried(int course, string member)
        {
            return examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == member)
                .Where(x => GetExamScheduleLocation(x.ExamScheduleLocationId).ExamSchedule.CourseId == course)
                .Count();
        }

        public string GetStatus(int course, string member)
        {
            var count = GetTried(course, member);

            return membershipStatusRepository.Get(x => x.Count == count - 1).FirstOrDefault().Name;
        }

        public string GetRegion(int region)
        {
            return this.Regions.Where(x => x.Id == region).FirstOrDefault().Name;
        }

        public ExamScheduleLocation GetExamScheduleLocation(int id)
        {
            return examScheduleRepository.GetLocations(x => x.Id == id).FirstOrDefault();
        }

        public int GetPrice(int membershipType, int course, string member)
        {
            DateTime now = DateTime.Now.Date;

            Models.Cost cost = costRepository.Get(x => x.CourseId == course 
                    && x.MembershipTypeId == membershipType
                    && x.PacketCost.ValidFrom <= now 
                    && (x.PacketCost.ValidTo == null || x.PacketCost.ValidTo >= now))
                .Where(x => x.MembershipStatu.Count == GetTried(course, member) - 1)
                .FirstOrDefault();

            return cost == null ? 0 : (int)cost.Amount;
        }

        public decimal GetPrice(int certification, int membershipType)
        {
            //PacketCost cost = certificationRepository.Find(certification).PacketCosts.FirstOrDefault();

            DateTime now = DateTime.Now.Date;

            PacketCostDetail cost = packetCostRepository.GetDetail(x => x.PacketCost.CertificationId == certification 
                                            && x.MembershipTypeId == membershipType
                                            && ).FirstOrDefault();

            return cost == null ? 0 : cost.Amount;
        }

        public string GetPaymentCode(ExamScheduleRegistrationDetail esrd)
        {
            int certificationId = esrd.ExamScheduleLocation.ExamSchedule.Course.CertificationId;
            string memberid = esrd.ExamScheduleRegistration.MemberId;

            CertificationMember m = certificationRepository.GetMembers(x => x.CertificationId == certificationId && x.MemberId == memberid).FirstOrDefault();
            string kode = m == null ? "" : m.ExamMemberId;

            string[] codes = kode.Split('/');
            string noTrans = codes[0] + "-" + esrd.ExamScheduleRegistration.Date.Date.Month + "/" + esrd.ExamScheduleRegistration.Date.Date.Year + "/" + esrd.ExamScheduleRegistration.Id;

            return noTrans;
        }

        public bool IsPacket(string member, int certification, int membershipType, int course)
        {
            if (course == 0)
            {
                return examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == member)
                    .Where(x => GetExamScheduleLocation(x.ExamScheduleLocationId).ExamSchedule.Course.CertificationId == certification)
                    .Select(x => x.ExamScheduleRegistrationId)
                    .Distinct()
                    .Count() == 1 &&
                    membershipTypeRepository.Find(membershipType) != null &&
                    membershipTypeRepository.Find(membershipType).CertificationMembershipTypes.Where(y => y.CertificationId == certification && y.Packet == 1).Count() > 0 &&
                    (course > 0 ? GetTried(course, member) == 1 : true);
            }
            else
            {
                return membershipTypeRepository.Find(membershipType).CertificationMembershipTypes.Where(y => y.CertificationId == certification && y.Packet == 1).Count() > 0 &&
                    (course > 0 ? GetTried(course, member) == 1 : true);
            }
        }

        public Models.Member Member { get; set; }

        public List<WebServiceRegion> Regions { get; set; }

        public Models.ExamScheduleRegistration Registration { get; set; }

        public string ExamMemberId { get; set; }
    }
}