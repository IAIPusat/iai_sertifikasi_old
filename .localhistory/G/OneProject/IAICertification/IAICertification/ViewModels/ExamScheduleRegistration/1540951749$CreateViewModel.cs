using IAICertification.Models;
using IAICertification.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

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
            return examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == member)
                .Where(x => GetExamScheduleLocation(x.ExamScheduleLocationId).ExamSchedule.CourseId == course)
                .Count();
        }

        public string GetStatus(int course, string member)
        {
            int count = GetTried(course, member);

            return membershipStatusRepository.FirstOrDefault(x => x.Count == count).Name;
        }

        public decimal GetPrice(int membershipType, int course, string member)
        {
            DateTime now = DateTime.Now.Date;

            Models.Cost cost = costRepository.Get(x => x.CourseId == course
                    && x.MembershipTypeId == membershipType
                    && x.PacketCost.ValidFrom <= now
                    && (x.PacketCost.ValidTo == null || x.PacketCost.ValidTo >= now))
                .Where(x => x.MembershipStatu.Count == GetTried(course, member))
                .FirstOrDefault();

            return cost == null ? 0 : cost.Amount;
        }

        public decimal GetPrice(int certification, int membershipType)
        {
            PacketCostDetail cost = packetCostRepository.GetDetail(x => x.PacketCost.CertificationId == certification
                                            && x.MembershipTypeId == membershipType
                                            && x.PacketCost.ValidFrom <= now
                                            && (x.PacketCost.ValidTo == null || x.PacketCost.ValidTo >= now)).FirstOrDefault();

            return (cost == null ? 0 : cost.Amount);
        }

        public string GetAgreement(int certification)
        {
            var a = certificationRepository.Find(certification).Agreement;
            return HttpUtility.HtmlDecode(a);
        }
        public ExamScheduleLocation GetExamScheduleLocation(int id)
        {
            return examScheduleRepository.GetLocations(x => x.Id == id).FirstOrDefault();
        }

        public bool IsPacket(string member, int certification, int membershipType, int course)
        {
            if (course == 0)
            {
                return examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == member)
                    .Where(x => GetExamScheduleLocation(x.ExamScheduleLocationId).ExamSchedule.Course.CertificationId == certification)
                    .Count() <= 0 &&
                    membershipTypeRepository.Find(membershipType) != null &&
                    membershipTypeRepository.Find(membershipType).CertificationMembershipTypes.Where(y => y.CertificationId == certification && y.Packet == 1).Count() > 0 &&
                    (course > 0 ? GetTried(course, member) == 0 : true);
            }
            else
            {
                return membershipTypeRepository.Find(membershipType).CertificationMembershipTypes.Where(y => y.CertificationId == certification && y.Packet == 1).Count() > 0 &&
                    (course > 0 ? GetTried(course, member) == 0 : true);
            }
        }

        public string GetRegion(int region)
        {
            return this.Regions.Where(x => x.Id == region).FirstOrDefault().Name;
        }

        public string MemberId { get; set; }

        public string MemberEmailIAI { get; set; }

        public int MembershipType { get; set; }

        public List<Models.MembershipType> MembershipTypes { get; set; }

        public int Certification { get; set; }

        public List<Models.Certification> Certifications { get; set; }

        public List<Models.Period> Periods { get; set; }

        public List<WebServiceRegion> Regions { get; set; }

        public List<Location> Locations { get; set; }

        public List<Models.DocumentType> Documents { get; set; }

        public List<ExamScheduleLocation> ExamSchedules { get; set; }
    }
}