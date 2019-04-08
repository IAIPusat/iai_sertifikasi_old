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
    public class IndexViewModel
    {
        private ExamScheduleRegistrationRepository examScheduleRegistrationRepository;
        private MembershipStatusRepository membershipStatusRepository;
        private PaymentWebService paymentWebService;
        private CertificationRepository certificationRepository;
        private ExamScheduleRepository examScheduleRepository;
        private CourseRepository courseRepository;
        private List<PaymentStatus> paymentStatuses;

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

        public int GetTried(int course, string member, Models.ExamScheduleRegistrationDetail examScheduleRegistrationDetail)
        {
            // Jika berdasarkan membershiptype
            //return examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == member
            //        && x.ExamScheduleRegistration.MembershipTypeId == membershipTypeId)
            //    .Where(x => GetExamScheduleLocation(x.ExamScheduleLocationId).ExamSchedule.CourseId == course)
            //    .Count();

            // jika berdasarkan masa berlaku sertifikasi
            Models.ExamScheduleRegistration examScheduleRegistration = examScheduleRegistrationDetail.ExamScheduleRegistration;

            int cId = courseRepository.Find(course).CertificationId;
            CertificationMember cm = certificationRepository.GetMembers(x => x.MemberId == member && x.CertificationId == cId)
                .Where(x => examScheduleRegistration.Date >= x.Date
                    && examScheduleRegistration.Date <= x.Date.AddYears(x.Certification.Duration)
                )
                .LastOrDefault();

            return examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == member)
                .Where(x => GetExamScheduleLocation(x.ExamScheduleLocationId).ExamSchedule.CourseId == course
                    && x.ExamScheduleRegistration.Date >= cm.Date
                    && x.ExamScheduleRegistration.Date <= cm.Date.AddYears(cm.Certification.Duration))
                .ToList().FindIndex(x => x.Id == examScheduleRegistrationDetail.Id);

            // jika keduanya
            //int cId = courseRepository.Find(course).CertificationId;
            //CertificationMember cm = certificationRepository.GetMembers(x => x.MemberId == member && x.CertificationId == cId).LastOrDefault();

            //return examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == member
            //        && x.ExamScheduleRegistration.MembershipTypeId == membershipTypeId)
            //    .Where(x => GetExamScheduleLocation(x.ExamScheduleLocationId).ExamSchedule.CourseId == course
            //        && x.ExamScheduleRegistration.Date >= cm.Date)
            //    .Count();

            // default
            //return examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == member)
            //    .Where(x => GetExamScheduleLocation(x.ExamScheduleLocationId).ExamSchedule.CourseId == course)
            //    .Count();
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

        public string GetMembershipStatus(int count)
        {
            return membershipStatusRepository.Get(x => x.Count == count).FirstOrDefault().Name;
        }

        public string GetStatus(int course, string member, Models.ExamScheduleRegistrationDetail examScheduleRegistrationDetail)
        {
            int count = GetTried(course, member, examScheduleRegistrationDetail);

            return membershipStatusRepository.FirstOrDefault(x => x.Count == count).Name;
        }

        public int GetVerified(int id)
        {
            List<ExamScheduleVerification> verif = examScheduleRegistrationRepository.GetVerifications(x => x.ExamScheduleRegistrationDetails
                                .Where(y => y.Id == id).Count() > 0).OrderByDescending(x => x.Date).ToList();

            return verif.Count() == 0 ? 0 : verif.FirstOrDefault().Approved;
        }

        public string GetRegion(int region)
        {
            return this.Regions.Where(x => x.Id == region).FirstOrDefault().Name;
        }
        public ExamScheduleLocation GetExamScheduleLocation(int id)
        {
            return examScheduleRepository.GetLocations(x => x.Id == id).FirstOrDefault();
        }

        public HttpRequestBase Request { get; set; }

        public Models.Member Member { get; set; }

        public string ExamMemberId { get; set; }

        public List<Models.Certification> Certifications { get; set; }

        public List<Models.Period> Periods { get; set; }

        public Dictionary<string, string> Dates { get; set; }

        public Dictionary<string, string> Times { get; set; }

        public List<WebServiceRegion> Regions { get; set; }

        public List<Location> Locations { get; set; }

        public Dictionary<int, string> Statuses { get; set; }

        public List<ExamScheduleRegistrationDetail> ExamScheduleRegistrations { get; set; }
    }
}