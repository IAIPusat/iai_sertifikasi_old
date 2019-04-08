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
    public class VerificationViewModel
    {
        private ExamScheduleRegistrationRepository examScheduleRegistrationRepository;
        private MembershipStatusRepository membershipStatusRepository;
        private DocumentRepository documentRepository;
        private MemberWebService memberWebService;
        private PaymentWebService paymentWebService;
        private DocumentTypeRepository documentTypeRepository;
        private ExamScheduleRepository examScheduleRepository;
        private CertificationRepository certificationRepository;
        private CourseRepository courseRepository;
        private List<PaymentStatus> paymentStatuses;

        public VerificationViewModel()
        {
            examScheduleRegistrationRepository = ExamScheduleRegistrationRepository.GetInstance();
            membershipStatusRepository = MembershipStatusRepository.GetInstance();
            documentRepository = DocumentRepository.GetInstance();
            documentTypeRepository = DocumentTypeRepository.GetInstance();
            memberWebService = MemberWebService.GetInstance();
            paymentWebService = PaymentWebService.GetInstance();
            examScheduleRepository = ExamScheduleRepository.GetInstance();
            certificationRepository = CertificationRepository.GetInstance();
            courseRepository = CourseRepository.GetInstance();
            paymentStatuses = new List<PaymentStatus>();
        }

        public int GetTried(int id, int course, string member, Models.ExamScheduleRegistration examScheduleRegistration)
        {
            // Jika berdasarkan membershiptype
            //return examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == member
            //        && x.ExamScheduleRegistration.MembershipTypeId == membershipTypeId)
            //    .Where(x => GetExamScheduleLocation(x.ExamScheduleLocationId).ExamSchedule.CourseId == course)
            //    .Count();

            // jika berdasarkan masa berlaku sertifikasi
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
                .ToList().FindIndex(x => x.Id == id);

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
            //    .ToList()
            //    .FindIndex(x => x.Id == id);
        }

        public async Task<int> GetPaymentStatus(List<ExamScheduleRegistrationDetail> details)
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

            return 0;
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

        public ExamScheduleLocation GetExamScheduleLocation(int id)
        {
            return examScheduleRepository.GetLocations(x => x.Id == id).FirstOrDefault();
        }

        public string GetStatus(int count, string member)
        {
            MembershipStatu temp = membershipStatusRepository.FirstOrDefault(x => x.Count == count);
            return temp == null ? "" : temp.Name;
        }

        public string GetDocumentStatus(int certification, string member)
        {
            int verified = documentRepository.Get()
                .Where(x => x.CertificationId == certification)
                .Where(x => x.MemberId == member)
                .Where(x => x.DocumentVerifications.Count() > 0)
                .ToList()
                .Count();

            int all = documentTypeRepository.Get()
                .Where(x => x.Certifications.Where(y => y.Id == certification).Count() > 0)
                .ToList()
                .Count();

            int uploaded = documentRepository.Get()
                .Where(x => x.CertificationId == certification)
                .Where(x => x.MemberId == member)
                .ToList()
                .Count();

            int approved = documentRepository.Get()
                .Where(x => x.CertificationId == certification)
                .Where(x => x.MemberId == member)
                .Where(x => x.DocumentVerifications.Count() > 0)
                .Where(x => x.DocumentVerifications.OrderByDescending(y => y.Date).FirstOrDefault().Approved == 1)
                .ToList()
                .Count();

            if (all > uploaded)
            {
                return "Belum Lengkap";
            }
            else if (all > verified)
            {
                return "Belum Diverifikasi";
            }
            else if (all > approved)
            {
                return "Ditolak";
            }
            else
            {
                return "Diterima";
            }
        }

        public List<Models.Member> Members { get; set; }

        public Models.Member GetMember(string email)
        {
            return Members.Where(x => x.EmailIAI == email).FirstOrDefault();
        }

        public async Task<Models.Member> GetMemberIn(string email)
        {
            return await memberWebService.GetMember(this.Request, email);
        }

        public HttpRequestBase Request;

        public string ExamMemberId { get; set; }

        public List<Models.Certification> Certifications { get; set; }

        public List<Models.Period> Periods { get; set; }

        public List<Course> Courses { get; set; }

        public Dictionary<int, string> Statuses { get; set; }

        public List<ExamScheduleRegistrationDetail> ExamScheduleRegistrations { get; set; }
    }
}