using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Extensions;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.ExamScheduleRegistration;
using IAICertification.WebServices;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using static IAICertification.Extensions.Enums;

namespace IAICertification.Controllers
{
    public class ExamScheduleRegistrationController : BaseController
    {
        private CertificationRepository certificationRepository;
        private MembershipTypeRepository membershipTypeRepository;
        private PeriodRepository periodRepository;
        private RegionRepository regionRepository;
        private DocumentTypeRepository documentTypeRepository;
        private ExamScheduleRegistrationRepository examScheduleRegistrationRepository;
        private ExamScheduleRepository examScheduleRepository;
        private DocumentRepository documentRepository;
        private CourseRepository courseRepository;
        private CaseSettingRepository caseSettingRepository;
        private CaseRepository caseRepository;
        private ExamCaseRepository examCaseRepository;
        private NotificationRepository notificationRepository;
        private EmailRepository emailRepository;
        private MemberWebService memberWebService;
        private PaymentWebService paymentWebService;

        public ExamScheduleRegistrationController()
        {
            certificationRepository = CertificationRepository.GetInstance();
            membershipTypeRepository = MembershipTypeRepository.GetInstance();
            periodRepository = PeriodRepository.GetInstance();
            regionRepository = RegionRepository.GetInstance();
            documentTypeRepository = DocumentTypeRepository.GetInstance();
            examScheduleRegistrationRepository = ExamScheduleRegistrationRepository.GetInstance();
            examScheduleRepository = ExamScheduleRepository.GetInstance();
            documentRepository = DocumentRepository.GetInstance();
            courseRepository = CourseRepository.GetInstance();
            caseSettingRepository = CaseSettingRepository.GetInstance();
            caseRepository = CaseRepository.GetInstance();
            examCaseRepository = ExamCaseRepository.GetInstance();
            notificationRepository = NotificationRepository.GetInstance();
            emailRepository = EmailRepository.GetInstance();
            memberWebService = MemberWebService.GetInstance();
            paymentWebService = PaymentWebService.GetInstance();
        }

        [AuthorizeUser(Type = "Member")]
        public Member Member()
        {
            return (Member)Session[Key.USER];
        }
        
        [AuthorizeUser (Type = "Member")]
        public ActionResult Index()
        {
            string memberId = Member().Id;

            List<ExamScheduleLocation> examSchedules = examScheduleRegistrationRepository.GetRegistrationDetails(x =>
                x.ExamScheduleRegistration.MemberId == memberId)
                .Select(x => x.ExamScheduleLocation)
                .Distinct()
                .ToList();

            IndexViewModel data = new IndexViewModel
            {
                Certifications = examSchedules.Select(x => x.ExamSchedule.Course.Certification).Distinct().ToList(),
                Dates = examSchedules.Select(x => x.ExamSchedule.ExamDate.ToShortDateString()).Distinct().ToDictionary(x => x, x => x),
                Periods = examSchedules.Select(x => x.ExamSchedule.Period).Distinct().ToList(),
                Locations = examSchedules.Select(x => x.Location).Distinct().ToList(),
                Times = examSchedules.Select(x => x.ExamSchedule.StartTime.ToTime() + " - " + x.ExamSchedule.EndTime.ToTime()).Distinct().ToDictionary(x => x, x => x),
                Statuses = new Dictionary<int, String>()
                            {
                                { 1, "Diterima" },
                                { -1, "Ditolak" },
                                { -2, "Belum Diverifikasi" }
                            },
                ExamMemberId = certificationRepository.GetMembers(x => x.MemberId == memberId).Count() <= 0 ? "-" : certificationRepository.GetMembers(x => x.MemberId == memberId).FirstOrDefault().ExamMemberId,
                Request = Request
            };
            data.Regions = regionRepository.GetByLocations(Request, data.Locations);
            data.Member = Member();

            SearchMyExamScheduleViewModel temp;

            if ((temp = (SearchMyExamScheduleViewModel)Session[Key.SEARCH_MY_EXAM_SCHEDULE]) != null)
            {
                data.ExamScheduleRegistrations = examScheduleRegistrationRepository.GetRegistrationDetails(x =>
                    (x.ExamScheduleRegistration.MemberId == memberId) &&
                    (temp.CertificationId == 0 ? true : x.ExamScheduleLocation.ExamSchedule.Course.CertificationId == temp.CertificationId) &&
                    (temp.LocationId == 0 ? true : x.ExamScheduleLocation.LocationId == temp.LocationId) &&
                    (temp.PeriodId == 0 ? true : x.ExamScheduleLocation.ExamSchedule.PeriodId == temp.PeriodId) &&
                    (temp.RegionId == -1 ? true : x.ExamScheduleLocation.Location.RegionId == temp.RegionId))
                    .Where(x => (temp.Date == null ? true : x.ExamScheduleLocation.ExamSchedule.ExamDate.ToShortDateString() == temp.Date) &&
                    (temp.Time == null ? true : (x.ExamScheduleLocation.ExamSchedule.StartTime.ToTime() + " - " + x.ExamScheduleLocation.ExamSchedule.EndTime.ToTime()) == temp.Time))
                    .Where(x => temp.StatusId == 0 ? true :
                                temp.StatusId == -2 ? x.ExamScheduleVerifications.Count() == 0 :
                        x.ExamScheduleVerifications.Count() > 0 &&
                        x.ExamScheduleVerifications.OrderByDescending(y => y.Date).FirstOrDefault().Approved == temp.StatusId)
                    .ToList();

                TempData["Certification"] = temp.CertificationId;
                TempData["Location"] = temp.LocationId;
                TempData["Period"] = temp.PeriodId;
                TempData["Region"] = temp.RegionId;
                TempData["Date"] = temp.Date;
                TempData["Status"] = temp.StatusId;
                TempData["Time"] = temp.Time;

                Session[Key.SEARCH_MY_EXAM_SCHEDULE] = null;
            }

            return View(data);
        }

        [AuthorizeUser(Type = "Member")]
        public ActionResult Create()
        {
            string memberId = Member().Id;
            DateTime start = DateTime.Now;
            DateTime end = DateTime.Now.AddDays(14);

            List<ExamScheduleLocation> examSchedules = examScheduleRepository.GetLocations(x =>
                    (x.ExamSchedule.ExamDate > start && x.ExamSchedule.ExamDate <= end) &&
                    (x.ExamScheduleRegistrationDetails.Where(y => y.ExamScheduleRegistration.MemberId == memberId).Count() <= 0))
                    .Where(x => examScheduleRegistrationRepository.GetRegistrationDetails(y =>
                        y.ExamScheduleRegistration.MemberId == memberId &&
                        y.ExamScheduleLocation.ExamSchedule.CourseId == x.ExamSchedule.CourseId &&
                        y.ExamScheduleLocation.ExamSchedule.ExamDate >= DateTime.Now
                    ).Count() <= 0)
                    .Distinct()
                    .ToList();

            CreateViewModel data = new CreateViewModel
            {
                MemberId = (Member().MemberId == null || Member().MemberId == "" ? "" : Member().MemberId),
                MemberEmailIAI = memberId,
                Certifications = examSchedules.Select(x => x.ExamSchedule.Course.Certification).Distinct().ToList(),
                MembershipTypes = examSchedules.SelectMany(x => x.ExamSchedule.Course.Certification.CertificationMembershipTypes.Select(y => y.MembershipType).Distinct().ToList()).Distinct().ToList(),
                Periods = examSchedules.Select(x => x.ExamSchedule.Period).Distinct().ToList(),
                Locations = examSchedules.Select(x => x.Location).Distinct().ToList(),
            };
            data.Regions = regionRepository.GetByLocations(Request, data.Locations);

            SearchExamScheduleViewModel temp;
            if ((temp = (SearchExamScheduleViewModel)Session[Key.SEARCH_EXAM_SCHEDULE]) != null)
            {

                data.Documents = documentTypeRepository.Get(x =>
                    (x.Certifications.Where(y => y.Id == temp.CertificationId).Count() > 0))
                    .ToList();

                data.ExamSchedules = examScheduleRepository.GetLocations(x =>
                    (x.ExamSchedule.ExamDate > start && x.ExamSchedule.ExamDate <= end) &&
                    (x.ExamScheduleRegistrationDetails.Where(y => y.ExamScheduleRegistration.MemberId == memberId).Count() <= 0) &&
                    (temp.CertificationId == 0 ? true : x.ExamSchedule.Course.CertificationId == temp.CertificationId) &&
                    (temp.PeriodId == 0 ? true : x.ExamSchedule.PeriodId == temp.PeriodId) &&
                    (temp.RegionId == -1 ? true : x.Location.RegionId == temp.RegionId) &&
                    (temp.LocationId == 0 ? true : x.LocationId == temp.LocationId))
                    .Where(x => examScheduleRegistrationRepository.GetRegistrationDetails(y =>
                        y.ExamScheduleRegistration.MemberId == memberId &&
                        y.ExamScheduleLocation.ExamSchedule.CourseId == x.ExamSchedule.CourseId &&
                        y.ExamScheduleLocation.ExamSchedule.ExamDate >= DateTime.Now
                    ).Count() <= 0)
                    .ToList();

                TempData["Certification"] = temp.CertificationId;
                TempData["Location"] = temp.LocationId;
                TempData["MembershipType"] = temp.MembershipTypeId;
                TempData["Period"] = temp.PeriodId;
                TempData["Region"] = temp.RegionId;

                Session[Key.SEARCH_EXAM_SCHEDULE] = null;
            }

            return View(data);
        }

        [HttpPost]
        [AuthorizeUser(Type = "Member")]
        public ActionResult GetRegistrationSpecification(SearchExamScheduleViewModel temp)
        {
            string memberId = Member().Id;
            DateTime start = DateTime.Now;
            DateTime end = DateTime.Now.AddDays(14);

            List<ExamScheduleLocation> examSchedules_1 = examScheduleRepository.GetLocations(x =>
                    (x.ExamSchedule.ExamDate > start && x.ExamSchedule.ExamDate <= end) &&
                    (x.ExamScheduleRegistrationDetails.Where(y => y.ExamScheduleRegistration.MemberId == memberId).Count() <= 0))
                    .Where(x => examScheduleRegistrationRepository.GetRegistrationDetails(y =>
                        y.ExamScheduleRegistration.MemberId == memberId &&
                        y.ExamScheduleLocation.ExamSchedule.CourseId == x.ExamSchedule.CourseId &&
                        y.ExamScheduleLocation.ExamSchedule.ExamDate >= DateTime.Now
                    ).Count() <= 0)
                    .Distinct()
                    .ToList();

            List<ExamScheduleLocation> examSchedules_2 = examSchedules_1.Where(x =>
                    (temp.CertificationId == 0 ? true : x.ExamSchedule.Course.CertificationId == temp.CertificationId) &&
                    (temp.PeriodId == 0 ? true : x.ExamSchedule.PeriodId == temp.PeriodId) &&
                    (temp.RegionId == -1 ? true : x.Location.RegionId == temp.RegionId) &&
                    (temp.LocationId == 0 ? true : x.LocationId == temp.LocationId))
                    .Distinct()
                    .ToList();

            CreateViewModel data = new CreateViewModel
            {
                Certifications = examSchedules_1
                    .Where(x => x.ExamSchedule.Course.Certification.CertificationMembershipTypes
                        .Where(y => temp.MembershipTypeId == 0 ? true : y.MembershipTypeId == temp.MembershipTypeId).Count() > 0)
                    .Select(x => x.ExamSchedule.Course.Certification).Distinct()
                    .Select(x => new Certification
                    {
                        Id = x.Id,
                        Name = x.Name
                    }).ToList(),
                MembershipTypes = examSchedules_1
                    .Where(x => x.ExamSchedule.Course.Certification.CertificationMembershipTypes
                        .Where(y => temp.CertificationId == 0 ? true : y.CertificationId == temp.CertificationId).Count() > 0)
                    .SelectMany(x => x.ExamSchedule.Course.Certification.CertificationMembershipTypes.Select(y => y.MembershipType).Distinct().ToList()).Distinct()
                    .Select(x => new MembershipType
                    {
                        Id = x.Id,
                        Name = x.Name
                    }).ToList(),
                Periods = examSchedules_2.Select(x => x.ExamSchedule.Period).Distinct()
                    .Select(x => new Period
                    {
                        Id = x.Id,
                        Name = x.Name
                    }).ToList(),
                Locations = examSchedules_2.Select(x => x.Location).Distinct().ToList()
                    .Select(x => new Location
                    {
                        Id = x.Id,
                        Name = x.Name,
                        RegionId = x.RegionId
                    }).ToList(),
            };
            data.Regions = regionRepository.GetByLocations(Request, data.Locations);

            return ResponseJson("success", JsonSerialize(data));
        }

        [HttpPost]
        [AuthorizeUser(Type = "Member")]
        public ActionResult GetMyRegistrationSpecification(SearchMyExamScheduleViewModel temp)
        {
            string memberId = Member().Id;

            List<ExamScheduleLocation> examSchedules_1 = examScheduleRegistrationRepository.GetRegistrationDetails(x =>
                (x.ExamScheduleRegistration.MemberId == memberId))
                .Select(x => x.ExamScheduleLocation)
                .Distinct()
                .ToList();

            List<ExamScheduleLocation> examSchedules_2 = examSchedules_1.Where(x =>
                (temp.CertificationId == 0 ? true : x.ExamSchedule.Course.CertificationId == temp.CertificationId) &&
                (temp.LocationId == 0 ? true : x.LocationId == temp.LocationId) &&
                (temp.PeriodId == 0 ? true : x.ExamSchedule.PeriodId == temp.PeriodId) &&
                (temp.RegionId == -1 ? true : x.Location.RegionId == temp.RegionId))
                .Where(x => (temp.Date == "0" ? true : x.ExamSchedule.ExamDate.ToShortDateString() == temp.Date) &&
                (temp.Time == "0" ? true : (x.ExamSchedule.StartTime.ToTime() + " - " + x.ExamSchedule.EndTime.ToTime()) == temp.Time))
                .Distinct()
                .ToList();

            IndexViewModel data = new IndexViewModel
            {
                Certifications = examSchedules_1.Select(x => x.ExamSchedule.Course.Certification).Distinct()
                    .Select(x => new Certification
                    {
                        Id = x.Id,
                        Name = x.Name
                    }).ToList(),
                Dates = examSchedules_2.Select(x => x.ExamSchedule.ExamDate.ToShortDateString()).Distinct()
                    .Select(x => x).ToDictionary(x => x, x => x),
                Periods = examSchedules_1.Where(x => temp.CertificationId == 0 ? true : x.ExamSchedule.Course.CertificationId == temp.CertificationId)
                    .Select(x => x.ExamSchedule.Period).Distinct()
                    .Select(x => new Period
                    {
                        Id = x.Id,
                        Name = x.Name
                    }).ToList(),
                Locations = examSchedules_2.Select(x => x.Location).Distinct()
                    .Select(x => new Location
                    {
                        Id = x.Id,
                        Name = x.Name,
                        RegionId = x.RegionId
                    }).ToList(),
                Times = examSchedules_2.Select(x => x.ExamSchedule.StartTime.ToTime() + " - " + x.ExamSchedule.EndTime.ToTime()).Distinct()
                    .Select(x => x).ToDictionary(x => x, x => x)
            };
            data.Regions = regionRepository.GetByLocations(Request, data.Locations);

            return ResponseJson("success", JsonSerialize(data));
        }

        [AuthorizeUser(Type = "Member")]
        public int GetStatus(int id)
        {
            List<DocumentVerification> verif = documentRepository.Find(id).DocumentVerifications.OrderByDescending(x => x.Date).ToList();

            return (verif.Count() == 0 ? 0 : verif.FirstOrDefault().Approved);
        }

        [HttpPost]
        [AuthorizeUser(Type = "Member")]
        public ActionResult SearchMyExamSchedule(SearchMyExamScheduleViewModel data)
        {
            Session[Key.SEARCH_MY_EXAM_SCHEDULE] = data;

            return ResponseJson("redirect", Url.Action("Index"));
        }

        [HttpPost]
        [AuthorizeUser(Type = "Member")]
        public ActionResult SearchExamSchedule(SearchExamScheduleViewModel data)
        {
            Session[Key.SEARCH_EXAM_SCHEDULE] = data;

            return ResponseJson("redirect", Url.Action("Create"));
        }

        [HttpPost]
        [AuthorizeUser(Type = "Member")]
        public ActionResult Create(CreatePostViewModel data)
        {
            if (ModelState.IsValid)
            {
                DateTime current = DateTime.Now;

                List<ExamScheduleRegistrationDetail> details = new List<ExamScheduleRegistrationDetail>();
                foreach (var item in data.Ids.Where(x => x.Value))
                {
                    details.Add(new ExamScheduleRegistrationDetail
                    {
                        ExamScheduleLocationId = item.Key
                    });
                }

                ExamScheduleRegistration examScheduleRegistration = new ExamScheduleRegistration
                {
                    MemberId = Member().Id,
                    MembershipTypeId = data.MembershipType,
                    Date = current,
                    Agreed = data.Agreement ? 1 : -1,
                    ExamScheduleRegistrationDetails = details,
                };
                examScheduleRegistrationRepository.Add(examScheduleRegistration);

                // Buat Transaksi Pembayaran
                decimal amount = 0;
                DetailViewModel temp = new DetailViewModel();
                foreach (var item in examScheduleRegistration.ExamScheduleRegistrationDetails)
                {
                    amount += (temp.IsPacket(Member().Id,
                        temp.GetExamScheduleLocation(item.ExamScheduleLocationId)
                            .ExamSchedule.Course.CertificationId,
                        data.MembershipType,
                        temp.GetExamScheduleLocation(item.ExamScheduleLocationId)
                            .ExamSchedule.CourseId) ? 0 : temp.GetPrice(data.MembershipType,
                                temp.GetExamScheduleLocation(item.ExamScheduleLocationId)
                                    .ExamSchedule.CourseId,
                                Member().Id));
                }

                amount = (temp.IsPacket(Member().Id,
                    temp.GetExamScheduleLocation(examScheduleRegistration.ExamScheduleRegistrationDetails
                        .FirstOrDefault().ExamScheduleLocationId)
                        .ExamSchedule.Course.CertificationId,
                    data.MembershipType, 0) ?
                        temp.GetPrice(temp.GetExamScheduleLocation(examScheduleRegistration
                            .ExamScheduleRegistrationDetails.FirstOrDefault().ExamScheduleLocationId)
                            .ExamSchedule.Course.CertificationId,
                        data.MembershipType) : amount);

                Session[Key.REGISTERED_SCHEDULE] = examScheduleRegistration;

                string kode = "";

                int examScheduleLocationId = details.FirstOrDefault().ExamScheduleLocationId;
                ExamScheduleLocation examScheduleLocation = examScheduleRepository.GetLocations(x => x.Id == examScheduleLocationId).FirstOrDefault();

                string memberId = Member().Id;
                if (certificationRepository.GetMembers(x => x.MemberId == memberId && x.CertificationId == examScheduleLocation.ExamSchedule.Course.CertificationId).Count() <= 0)
                {
                    CertificationMember certificationMember = new CertificationMember
                    {
                        CertificationId = examScheduleLocation.ExamSchedule.Course.CertificationId,
                        Date = current,
                        MemberId = Member().Id
                    };

                    kode = (certificationRepository.GetMembers(x => x.CertificationId == examScheduleLocation.ExamSchedule.Course.CertificationId).OrderBy(x => x.Date).LastOrDefault() ?? new CertificationMember() { ExamMemberId = "0/0/0" }).ExamMemberId;
                    certificationMember.ExamMemberId = certificationRepository.Find(certificationMember.CertificationId).Code + "/" + current.Year + "/" + (int.Parse(kode.Split('/')[2]) + 1);
                    kode = certificationMember.ExamMemberId;

                    certificationRepository.AddMember(certificationMember);
                }
                else
                {
                    kode = certificationRepository.GetMembers(x => x.MemberId == memberId && x.CertificationId ==  examScheduleLocation.ExamSchedule.Course.CertificationId).FirstOrDefault().ExamMemberId;
                }

                paymentWebService.AddPayment(Request, examScheduleRegistration, amount, Member(), kode);
            }

            return ResponseJson("successAndRedirect", "Registrasi ujian telah disimpan", Url.Action("Detail"));
        }

        [AuthorizeUser(Type = "Member")]
        public ActionResult Detail()
        {
            if (Session[Key.REGISTERED_SCHEDULE] == null)
            {
                return RedirectToAction("Create");
            }
            else
            {
                DetailViewModel data = new DetailViewModel
                {
                    Registration = examScheduleRegistrationRepository.Find(((ExamScheduleRegistration)Session[Key.REGISTERED_SCHEDULE]).Id),
                    Member = Member(),
                    Regions = regionRepository.Get(Request)
                };

                int examScheduleLocationId = data.Registration.ExamScheduleRegistrationDetails
                        .FirstOrDefault().ExamScheduleLocationId;
                ExamScheduleLocation loc = examScheduleRepository.GetLocations(x => x.Id == examScheduleLocationId).FirstOrDefault();
                string memberId = Member().Id;
                data.ExamMemberId = certificationRepository.GetMembers(x => x.MemberId == memberId && x.CertificationId == loc.ExamSchedule
                        .Course.CertificationId).FirstOrDefault().ExamMemberId;

                return View(data);
            }

        }

        [HttpPost]
        [AuthorizeUser(Type = "Member")]
        public ActionResult Previewed(int id, int periodId)
        {
            Member temp = memberWebService.GetMember(Request, Member().EmailIAI);

            DateTime now = DateTime.Now.Date;
            string memberId = Member().Id;

            IndexViewModel data = new IndexViewModel
            {
                ExamScheduleRegistrations = examScheduleRegistrationRepository
                                            .GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == memberId
                                                && x.ExamScheduleLocation.ExamSchedule.ExamDate >= now
                                                && x.ExamScheduleLocation.ExamSchedule.Course.CertificationId == id
                                                && x.ExamScheduleLocation.ExamSchedule.PeriodId == periodId)
                                            .Where(x => GetVerified(x.Id) == 1)
                                            .ToList(),
                Member = temp,
                Request = Request
            };

            Session[Key.PREVIEWED_DATA] = data;

            if (data.ExamScheduleRegistrations.Count() > 0)
                return ResponseJson("redirect", Url.Action("Previewed"));
            else if (examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == memberId
                                                && x.ExamScheduleLocation.ExamSchedule.ExamDate >= now
                                                && x.ExamScheduleLocation.ExamSchedule.Course.CertificationId == id
                                                && x.ExamScheduleLocation.ExamSchedule.PeriodId == periodId).Count() <= 0)
                return ResponseJson("error", "Anda tidak memiliki jadwal ujian yang akan datang");
            else
                return ResponseJson("error", "Anda memiliki ujian yang belum diverifikasi");
        }

        [AuthorizeUser(Type = "Member")]
        public int GetVerified(int id)
        {
            List<ExamScheduleVerification> verif = examScheduleRegistrationRepository.GetVerifications(x => x.ExamScheduleRegistrationDetails
                                .Where(y => y.Id == id).Count() > 0)
                .OrderByDescending(x => x.Date).ToList();

            return verif.Count() == 0 ? 0 : verif.FirstOrDefault().Approved;
        }

        [AuthorizeUser(Type = "Member")]
        public ActionResult Previewed()
        {
            IndexViewModel data = (IndexViewModel)Session[Key.PREVIEWED_DATA];

            Session[Key.MEMBER] = data.Member;
            Session[Key.MEMBER_NAME] = data.Member.Name;
            Session[Key.MEMBER_PHOTO] = data.Member.Photo;
            Session["Certification Image"] = "/Files/" + data.ExamScheduleRegistrations.FirstOrDefault().ExamScheduleLocation.ExamSchedule.Course.Certification.Image;

            return View(data);
        }

        [AuthorizeUser(Type = "Member")]
        public ActionResult Payment(string id)
        {
            PaymentViewModel data = new PaymentViewModel
            {
                Data = paymentWebService.OpenPayment(id)
            };

            return View(data);
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult Verification()
        {
            VerificationViewModel data = new VerificationViewModel
            {
                Certifications = certificationRepository.GetActive(),
                Statuses = new Dictionary<int, String>()
                            {
                                { 1, "Diterima" },
                                { -1, "Ditolak" },
                                { -2, "Belum DiVerifikasi" }
                            },
                Courses = courseRepository.Get(),
                Periods = periodRepository.Get(),
                Request = Request,
            };

            SearchRegistrationViewModel temp;
            if ((temp = (SearchRegistrationViewModel)Session[Key.SEARCH_REGISTRATION]) != null)
            {
                data.ExamScheduleRegistrations = examScheduleRegistrationRepository.GetRegistrationDetails(x =>
                    (temp.CertificationId == 0 ? true : x.ExamScheduleLocation.ExamSchedule.Course.CertificationId == temp.CertificationId)
                    && (temp.PeriodId == 0 ? true : x.ExamScheduleLocation.ExamSchedule.PeriodId == temp.PeriodId)
                    && (temp.StatusId == 0 ? true :
                            temp.StatusId == -2 ? x.ExamScheduleVerifications.Count() == 0 :
                                x.ExamScheduleVerifications.OrderByDescending(y => y.Date).FirstOrDefault().Approved == temp.StatusId)
                    && (temp.CourseId == 0 ? true : x.ExamScheduleLocation.ExamSchedule.CourseId == temp.CourseId)).ToList();

                TempData["Certification"] = temp.CertificationId;
                TempData["Course"] = temp.CourseId;
                TempData["Period"] = temp.PeriodId;
                TempData["Status"] = temp.StatusId;

                Session[Key.SEARCH_REGISTRATION] = null;
            }

            return View(data);
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult SearchRegistration(SearchRegistrationViewModel data)
        {
            Session[Key.SEARCH_REGISTRATION] = data;

            return RedirectToAction("Verification");
        }

        [HttpPost]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Verification(VerificationPostViewModel data)
        {
            User u = (User)Session[Key.ADMIN];

            ExamScheduleVerification examScheduleVerification = new ExamScheduleVerification
            {
                Approved = data.Status,
                Date = DateTime.Now,
                Description = data.Description,
                UserId = u.Id,
            };

            Dictionary<string, ExamScheduleRegistrationDetail> forEmail = new Dictionary<string, ExamScheduleRegistrationDetail>();

            foreach (var item in data.Ids.Where(x => x.Value))
            {
                ExamScheduleRegistrationDetail detail = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.Id == item.Key).FirstOrDefault();

                examScheduleVerification.ExamScheduleRegistrationDetails.Add(detail);

                forEmail.Add(detail.ExamScheduleRegistration.MemberId, detail);
            }

            examScheduleRegistrationRepository.AddVerification(examScheduleVerification);

            if (examScheduleVerification.Approved == 1)
            {
                List<ExamSchedule> examSchedules = examScheduleVerification
                    .ExamScheduleRegistrationDetails
                    .Select(x => x.ExamScheduleLocation.ExamSchedule).Distinct().ToList();

                foreach (var item in examSchedules.Select(x => x.CourseId).Distinct().ToList())
                {
                    CaseSetting caseSetting = caseSettingRepository.Get(x => x.CourseId == item).FirstOrDefault();

                    if (caseSetting == null)
                        continue;

                    GenerateExamCase(caseSetting, examSchedules.Where(x => x.CourseId == item && x.ExamDate.Date.Add(x.StartTime) >= DateTime.Now).ToList());
                }
            }
            //else
            //{
            //    foreach (var item in examScheduleVerification.ExamScheduleRegistrationDetails)
            //    {
            //        List<ExamCase> removed = examCaseRepository.Get(x => x.ExamScheduleRegistrationDetailId == item.Id).ToList();
            //        examCaseRepository.Delete(removed);
            //    }
            //}

            Email e = emailRepository.Find(1015).Clone();
            string content_ori = e.Content;
            string content = e.Content;

            foreach (var item in forEmail)
            {
                content = content_ori;

                content = content.Replace("{SERTIFIKASI}", item.Value.ExamScheduleLocation.ExamSchedule.Course.Certification.Name);
                content = content.Replace("{SUBJEKUJIAN}", item.Value.ExamScheduleLocation.ExamSchedule.Course.Name);
                content = content.Replace("{PERIODE}", item.Value.ExamScheduleLocation.ExamSchedule.Period.Name);
                content = content.Replace("{TANGGALUJIAN}", item.Value.ExamScheduleLocation.ExamSchedule.ExamDate.ToShortDateString());
                content = content.Replace("{WAKTUMULAI}", item.Value.ExamScheduleLocation.ExamSchedule.StartTime.ToTime());
                content = content.Replace("{LOKASI}", item.Value.ExamScheduleLocation.Location.Name);
                content = content.Replace("{STATUS}", examScheduleVerification.Approved == 1 ? "diterima" : "ditolak");

                Notification n = new Notification
                {
                    From = u.Id == 0 ? u.EmailIAI : u.Id.ToString(),
                    To = item.Key,
                    Subject = "Status Penerimaan Ujian",
                    SendOn = DateTime.Now,
                    Content = content,
                };
                notificationRepository.Add(n);

                e.Content = content;

                SendEmail(item.Key, e);
            }

            return ResponseJson("successAndRedirect", "Persetujuan registrasi ujian telah disimpan", Url.Action("Verification"));
        }


        [AuthorizeUser(Type = "Admin")]
        public void SendEmail(string to, Email e)
        {
            if (to != null && to != "")
            {
                e.Send(to);
            }
        }

        [AuthorizeUser(Type = "Admin")]
        public int GenerateExamCase(CaseSetting data, List<ExamSchedule> examschedules)
        {
            List<ExamCase> caseToAdd = new List<ExamCase>();
            
            DateTime today = DateTime.Now.Date;

            foreach (var item in examschedules)
            {
                List<ExamCase> removed = examCaseRepository.Get(x => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.Id == item.Id).ToList();
                examCaseRepository.Delete(removed);
            }

            Random rand = new Random();

            int approve = (int)CaseStatusDesc.Diterima;
            List<Case> cases = caseRepository.Get(x => x.CaseMakerDetail.CaseMaking.CourseId == data.CourseId
                                                && x.CaseReviews.Count() > 0
                                                && x.CaseMakerDetail.CaseMaking.CaseRole.Name.ToLower() == "soal ujian")
                                            .Where(x => x.CaseReviews.OrderBy(y => y.ReviewDate).LastOrDefault().Status == approve)
                                            .Where(x => x.EfectiveStartDate.HasValue && x.EfectiveStartDate.Value <= DateTime.Now.Date)
                                            .Where(x => !x.EfectiveEndDate.HasValue || (x.EfectiveEndDate.HasValue && x.EfectiveEndDate >= DateTime.Now.Date))
                                            .Where(x => !x.ExpiredDate.HasValue || (x.ExpiredDate.HasValue && x.ExpiredDate >= DateTime.Now.Date))
                                            .ToList();

            foreach (var i in examschedules.ToList())
            {
                foreach (var j in i.ExamScheduleLocations.SelectMany(x => x.ExamScheduleRegistrationDetails).ToList())
                {
                    List<Case> tempCases = new List<Case>(cases);

                    foreach (var k in data.CaseSettingDetails.ToList())
                    {
                        foreach (var l in k.CaseSettingDetailDifficulties.ToList())
                        {
                            for (int m = 0; m < l.CaseCount; m++)
                            {
                                List<Case> temp = tempCases.Where(x => x.CaseMakerDetail.CaseMaking.CaseTypeId == k.CaseTypeId
                                                            && x.CaseDifficultyId == l.CaseDifficultyId).ToList();

                                int count = temp.Select(x => x.SyllabusSubMaterial.Syllabu).Distinct().Count();
                                if (count <= 0) return -1;

                                Syllabu syllabus = temp.Select(x => x.SyllabusSubMaterial.Syllabu).Distinct().OrderBy(x => x.Id).ElementAt(m % count);

                                count = temp.Select(x => x.SyllabusSubMaterial).Where(x => x.SyllabusId == syllabus.Id).Distinct().Count();
                                if (count <= 0) return -1;

                                int syllabus_idx = rand.Next(count);
                                int subMaterialId = temp.Select(x => x.SyllabusSubMaterial).Where(x => x.SyllabusId == syllabus.Id).Distinct().ElementAt(syllabus_idx).Id;

                                List<Case> specCase = temp.Where(x => x.SyllabusSubMaterialId == subMaterialId).ToList();

                                if (specCase.Count <= 0) return -1;

                                int idx = rand.Next(specCase.Count);
                                Case c = specCase.ElementAt(idx);
                                c = GetParent(c, caseToAdd);

                                caseToAdd.Add(new ExamCase
                                {
                                    CaseId = c.Id,
                                    ExamScheduleRegistrationDetailId = j.Id
                                });

                                tempCases.Remove(c);
                            }
                        }
                    }
                }
            }

            examCaseRepository.Add(caseToAdd);

            return 0;
        }

        [AuthorizeUser(Type = "Admin")]
        public Case GetParent(Case c, List<ExamCase> cases)
        {
            if (c.GroupId != null && cases.Where(x => x.CaseId == c.GroupId).Count() <= 0)
                return GetParent(c.Case2, cases);
            else
                return c;
        }

        [AuthorizeUser(Type = "Member")]
        public ActionResult GetDateByCertification(int id)
        {
            List<String> dates = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == Member().Id)
                .Where(x => x.ExamScheduleLocation.ExamSchedule.Course.CertificationId == id)
                .Select(x => x.ExamScheduleLocation.ExamSchedule.ExamDate.ToShortDateString())
                .Distinct()
                .ToList();

            return ResponseJson("success", JsonSerialize(dates));
        }

        [AuthorizeUser(Type = "Member")]
        public ActionResult GetTimeByCertification(int id)
        {
            List<String> times = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == Member().Id)
                .Where(x => x.ExamScheduleLocation.ExamSchedule.Course.CertificationId == id)
                .Select(x => (x.ExamScheduleLocation.ExamSchedule.StartTime.ToString() + " - " + x.ExamScheduleLocation.ExamSchedule.EndTime.ToString()))
                .Distinct()
                .ToList();

            return ResponseJson("success", JsonSerialize(times));
        }

        [AuthorizeUser(Type = "Member")]
        public ActionResult GetDateByPeriod(int id)
        {
            List<String> dates = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == Member().Id)
                .Where(x => x.ExamScheduleLocation.ExamSchedule.PeriodId == id)
                .Select(x => x.ExamScheduleLocation.ExamSchedule.ExamDate.ToShortDateString())
                .Distinct()
                .ToList();

            return ResponseJson("success", JsonSerialize(dates));
        }

        [AuthorizeUser(Type = "Member")]
        public ActionResult GetTimeByPeriod(int id)
        {
            List<String> times = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == Member().Id)
                .Where(x => x.ExamScheduleLocation.ExamSchedule.PeriodId == id)
                .Select(x => (x.ExamScheduleLocation.ExamSchedule.StartTime.ToString() + " - " + x.ExamScheduleLocation.ExamSchedule.EndTime.ToString()))
                .Distinct()
                .ToList();

            return ResponseJson("success", JsonSerialize(times));
        }
    }
}