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
using System.Threading.Tasks;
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
        private CaseDifficultyRepository caseDifficultyRepository;
        private ExamResultRepository examResultRepository;
        private ExamScoreRepository examScoreRepository;
        private YudisiumRepository yudisiumRepository;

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
            caseDifficultyRepository = CaseDifficultyRepository.GetInstance();
            examResultRepository = ExamResultRepository.GetInstance();
            examScoreRepository = ExamScoreRepository.GetInstance();
            yudisiumRepository = YudisiumRepository.GetInstance();
        }

        [AuthorizeUser(Type = "Member")]
        public Member Member()
        {
            return (Member)Session[Key.USER];
        }
        
        [AuthorizeUser (Type = "Member")]
        public async Task<ActionResult> Index()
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
                ExamMemberId = certificationRepository.GetMembers(x => x.MemberId == memberId).Count() <= 0 ? "-" : certificationRepository.GetMembers(x => x.MemberId == memberId).LastOrDefault().ExamMemberId,
                Request = Request
            };
            data.Regions = await regionRepository.GetByLocations(Request, data.Locations);
            data.Member = Member();

            data.ExamScheduleRegistrations = examScheduleRegistrationRepository.GetRegistrationDetails(x =>
                (x.ExamScheduleRegistration.MemberId == memberId)).ToList();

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

                await data.GetPaymentStatus(data.ExamScheduleRegistrations);

                Session[Key.SEARCH_MY_EXAM_SCHEDULE] = null;
            }

            return View(data);
        }

        [AuthorizeUser(Type = "Member")]
        public async Task<ActionResult> Create()
        {
            string memberId = Member().Id;
            DateTime start = DateTime.Now;
            DateTime end = DateTime.Now.AddDays(14);

            List<ExamScheduleLocation> examSchedules = examScheduleRepository.GetLocations(x =>
                    (x.ExamSchedule.ExamDate > start && x.ExamSchedule.ExamDate <= end)
                    //&& (x.ExamScheduleRegistrationDetails.Where(y => y.ExamScheduleRegistration.MemberId == memberId).Count() <= 0)
                    ).Where(x => examScheduleRegistrationRepository.GetRegistrationDetails(y =>
                        y.ExamScheduleRegistration.MemberId == memberId &&
                        y.ExamScheduleLocation.ExamSchedule.CourseId == x.ExamSchedule.CourseId
                    ).Where(y => y.ExamScheduleLocation.ExamSchedule.ExamDate.Add(y.ExamScheduleLocation.ExamSchedule.EndTime) >= DateTime.Now)
                    .Where(y => y.ExamScheduleVerifications.LastOrDefault() == null 
                        || y.ExamScheduleVerifications.LastOrDefault().Approved == 1).Count() <= 0)
                    .Distinct()
                    .ToList();

            examSchedules = examScheduleRepository.GetLocations(x =>
                    (x.ExamSchedule.ExamDate > start && x.ExamSchedule.ExamDate <= end) &&
                    (x.ExamScheduleRegistrationDetails.Where(y => y.ExamScheduleRegistration.MemberId == memberId).Count() <= 0) )
                    .Where(x => examScheduleRegistrationRepository.GetRegistrationDetails(y =>
                        y.ExamScheduleRegistration.MemberId == memberId &&
                        y.ExamScheduleLocation.ExamSchedule.CourseId == x.ExamSchedule.CourseId &&
                        y.ExamScheduleLocation.ExamSchedule.ExamDate >= DateTime.Now
                    ).Count() <= 0)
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
            data.Regions = await regionRepository.GetByLocations(Request, data.Locations);
            data.ExamSchedules = examSchedules;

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
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Member")]
        public ActionResult GetNeededDocuments(int Id)
        {
            Certification certification = certificationRepository.Find(Id);
            string memberId = Member().Id;

            var documents = certification.DocumentTypes.Select(x => new
            {
                x.Id,
                x.Name,
                Status = x.Documents.Where(y => y.MemberId == memberId
                    && y.CertificationId == Id
                ).Count() <= 0 ? "" :
                    (x.Documents.Where(y => y.MemberId == memberId
                        && y.CertificationId == Id
                    ).LastOrDefault().DocumentVerifications.Count() < 1 ? "Belum Diverifikasi" :
                        (x.Documents.Where(y => y.MemberId == memberId
                            && y.CertificationId == Id
                        ).LastOrDefault().DocumentVerifications
                            .OrderByDescending(z => z.Date)
                            .FirstOrDefault().Approved == -1 ? "Ditolak" : "Diterima")),
                Download = x.Documents.Where(y => y.MemberId == memberId
                    && y.CertificationId == Id
                ).Count() <= 0 ? "" :
                    ("/Files/" + x.Documents.Where(y => y.MemberId == memberId
                        && y.CertificationId == Id
                    ).LastOrDefault().Path),
                UploadDate = x.Documents.Where(y => y.MemberId == memberId
                && y.CertificationId == Id
                ).Count() <= 0 ? "" :
                    (x.Documents.Where(y => y.MemberId == memberId
                        && y.CertificationId == Id
                    ).LastOrDefault().UploadedDate.ToShortDateString()),
            });

            return ResponseJson("success", JsonSerialize(documents));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Member")]
        public async Task<ActionResult> GetRegistrationSpecification(SearchExamScheduleViewModel temp)
        {
            string memberId = Member().Id;
            DateTime start = DateTime.Now;
            DateTime end = DateTime.Now.AddDays(14);

            List<ExamScheduleLocation> examSchedules_1 = examScheduleRepository.GetLocations(x =>
                    (x.ExamSchedule.ExamDate > start && x.ExamSchedule.ExamDate <= end)
                    //&& (x.ExamScheduleRegistrationDetails.Where(y => y.ExamScheduleRegistration.MemberId == memberId).Count() <= 0)
                    ).Where(x => examScheduleRegistrationRepository.GetRegistrationDetails(y =>
                        y.ExamScheduleRegistration.MemberId == memberId &&
                        y.ExamScheduleLocation.ExamSchedule.CourseId == x.ExamSchedule.CourseId
                    ).Where(y => y.ExamScheduleLocation.ExamSchedule.ExamDate.Add(y.ExamScheduleLocation.ExamSchedule.EndTime) >= DateTime.Now)
                    .Where(y => y.ExamScheduleVerifications.LastOrDefault() == null 
                        || y.ExamScheduleVerifications.LastOrDefault().Approved == 1).Count() <= 0)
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
                Periods = examSchedules_1.Where(x =>
                    (temp.CertificationId == 0 ? true : x.ExamSchedule.Course.CertificationId == temp.CertificationId) &&
                    (temp.RegionId == -1 ? true : x.Location.RegionId == temp.RegionId) &&
                    (temp.LocationId == 0 ? true : x.LocationId == temp.LocationId))
                    .Distinct()
                    .ToList().Select(x => x.ExamSchedule.Period).Distinct()
                    .Select(x => new Period
                    {
                        Id = x.Id,
                        Name = x.Name
                    }).ToList(),
                Locations = examSchedules_1.Where(x =>
                    (temp.CertificationId == 0 ? true : x.ExamSchedule.Course.CertificationId == temp.CertificationId) &&
                    (temp.PeriodId == 0 ? true : x.ExamSchedule.PeriodId == temp.PeriodId) &&
                    (temp.RegionId == -1 ? true : x.Location.RegionId == temp.RegionId))
                    .Distinct()
                    .ToList().Select(x => x.Location).Distinct().ToList()
                    .Select(x => new Location
                    {
                        Id = x.Id,
                        Name = x.Name,
                        RegionId = x.RegionId
                    }).ToList(),
            };
            data.Regions = await regionRepository.GetByLocations(Request, examSchedules_1.Where(x =>
                    (temp.CertificationId == 0 ? true : x.ExamSchedule.Course.CertificationId == temp.CertificationId) &&
                    (temp.PeriodId == 0 ? true : x.ExamSchedule.PeriodId == temp.PeriodId) &&
                    (temp.LocationId == 0 ? true : x.LocationId == temp.LocationId))
                    .Distinct()
                    .ToList().Select(x => x.Location).Distinct().ToList()
                    .Select(x => new Location
                    {
                        Id = x.Id,
                        Name = x.Name,
                        RegionId = x.RegionId
                    }).ToList());

            return ResponseJson("success", JsonSerialize(data));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Member")]
        public async Task<ActionResult> GetMyRegistrationSpecification(SearchMyExamScheduleViewModel temp)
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
                Dates = examSchedules_1.Where(x =>
                (temp.CertificationId == 0 ? true : x.ExamSchedule.Course.CertificationId == temp.CertificationId) &&
                (temp.LocationId == 0 ? true : x.LocationId == temp.LocationId) &&
                (temp.PeriodId == 0 ? true : x.ExamSchedule.PeriodId == temp.PeriodId) &&
                (temp.RegionId == -1 ? true : x.Location.RegionId == temp.RegionId))
                .Where(x => 
                (temp.Time == "0" ? true : (x.ExamSchedule.StartTime.ToTime() + " - " + x.ExamSchedule.EndTime.ToTime()) == temp.Time))
                .Distinct()
                .ToList().Select(x => x.ExamSchedule.ExamDate.ToShortDateString()).Distinct()
                    .Select(x => x).ToDictionary(x => x, x => x),
                Periods = examSchedules_1.Where(x => temp.CertificationId == 0 ? true : x.ExamSchedule.Course.CertificationId == temp.CertificationId)
                    .Select(x => x.ExamSchedule.Period).Distinct()
                    .Select(x => new Period
                    {
                        Id = x.Id,
                        Name = x.Name
                    }).ToList(),
                Locations = examSchedules_1.Where(x =>
                (temp.CertificationId == 0 ? true : x.ExamSchedule.Course.CertificationId == temp.CertificationId) &&
                (temp.PeriodId == 0 ? true : x.ExamSchedule.PeriodId == temp.PeriodId) &&
                (temp.RegionId == -1 ? true : x.Location.RegionId == temp.RegionId))
                .Where(x => (temp.Date == "0" ? true : x.ExamSchedule.ExamDate.ToShortDateString() == temp.Date) &&
                (temp.Time == "0" ? true : (x.ExamSchedule.StartTime.ToTime() + " - " + x.ExamSchedule.EndTime.ToTime()) == temp.Time))
                .Distinct()
                .ToList().Select(x => x.Location).Distinct()
                    .Select(x => new Location
                    {
                        Id = x.Id,
                        Name = x.Name,
                        RegionId = x.RegionId
                    }).ToList(),
                Times = examSchedules_1.Where(x =>
                (temp.CertificationId == 0 ? true : x.ExamSchedule.Course.CertificationId == temp.CertificationId) &&
                (temp.LocationId == 0 ? true : x.LocationId == temp.LocationId) &&
                (temp.PeriodId == 0 ? true : x.ExamSchedule.PeriodId == temp.PeriodId) &&
                (temp.RegionId == -1 ? true : x.Location.RegionId == temp.RegionId))
                .Where(x => (temp.Date == "0" ? true : x.ExamSchedule.ExamDate.ToShortDateString() == temp.Date))
                .Distinct()
                .ToList().Select(x => x.ExamSchedule.StartTime.ToTime() + " - " + x.ExamSchedule.EndTime.ToTime()).Distinct()
                    .Select(x => x).ToDictionary(x => x, x => x)
            };
            data.Regions = await regionRepository.GetByLocations(Request, examSchedules_1.Where(x =>
                (temp.CertificationId == 0 ? true : x.ExamSchedule.Course.CertificationId == temp.CertificationId) &&
                (temp.LocationId == 0 ? true : x.LocationId == temp.LocationId) &&
                (temp.PeriodId == 0 ? true : x.ExamSchedule.PeriodId == temp.PeriodId))
                .Where(x => (temp.Date == "0" ? true : x.ExamSchedule.ExamDate.ToShortDateString() == temp.Date) &&
                (temp.Time == "0" ? true : (x.ExamSchedule.StartTime.ToTime() + " - " + x.ExamSchedule.EndTime.ToTime()) == temp.Time))
                .Distinct()
                .ToList().Select(x => x.Location).Distinct()
                    .Select(x => new Location
                    {
                        Id = x.Id,
                        Name = x.Name,
                        RegionId = x.RegionId
                    }).ToList());

            return ResponseJson("success", JsonSerialize(data));
        }

        [AuthorizeUser(Type = "Member")]
        public int GetStatus(int id)
        {
            List<DocumentVerification> verif = documentRepository.Find(id).DocumentVerifications.OrderByDescending(x => x.Date).ToList();

            return (verif.Count() == 0 ? 0 : verif.FirstOrDefault().Approved);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Member")]
        public ActionResult SearchMyExamSchedule(SearchMyExamScheduleViewModel data)
        {
            Session[Key.SEARCH_MY_EXAM_SCHEDULE] = data;

            return ResponseJson("redirect", Url.Action("Index"));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Member")]
        public ActionResult SearchExamSchedule(SearchExamScheduleViewModel data)
        {
            Session[Key.SEARCH_EXAM_SCHEDULE] = data;

            return ResponseJson("redirect", Url.Action("Create"));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Member")]
        public ActionResult CreateValidation(CreatePostViewModel data)
        {
            Member member = Member();

            if (data.Ids.Where(x => x.Value).Select(x => x.Key)
                    .Where(x => examScheduleRepository.GetLocations(y => y.Id == x).FirstOrDefault()
                        .ExamSchedule.Course.Certification.Requirement == 1).Count() > 0
                && (member.ExpiredDate == null || member.ExpiredDate == ""
                || DateTime.ParseExact(member.ExpiredDate, "yyyyMMdd", null) < DateTime.Now.Date))
                return ResponseJson("error", "Anda tidak dapat mendaftar karena anda bukan anggota aktif");

            string memberId = member.Id;

            DateTime current = DateTime.Now;

            data.Ids = data.Ids.Where(x => x.Value).ToDictionary(x => x.Key, x => x.Value);

            foreach (var item in data.Ids)
            {
                ExamScheduleLocation loc = examScheduleRepository.GetLocations(x => x.Id == item.Key).FirstOrDefault();

                List<ExamScheduleLocation> tempLocs = examScheduleRepository.GetLocations(x => x.Id != item.Key
                    && x.ExamSchedule.CourseId == loc.ExamSchedule.CourseId
                ).Where(x => data.Ids.ContainsKey(x.Id)).ToList();

                if (tempLocs.Count() > 0)
                    return ResponseJson("error", "Anda tidak bisa mendaftar lebih dari 1 jadwal untuk subjek ujian yang sama");

                List<ExamScheduleLocation> locs = examScheduleRepository.GetLocations(x => x.Id != item.Key
                        && x.ExamSchedule.ExamDate == loc.ExamSchedule.ExamDate
                        && (
                                (x.ExamSchedule.StartTime >= loc.ExamSchedule.StartTime && x.ExamSchedule.StartTime <= loc.ExamSchedule.EndTime)
                                || (x.ExamSchedule.EndTime >= loc.ExamSchedule.StartTime && x.ExamSchedule.EndTime <= loc.ExamSchedule.EndTime)
                                || (loc.ExamSchedule.StartTime >= x.ExamSchedule.StartTime && loc.ExamSchedule.StartTime <= x.ExamSchedule.EndTime)
                                || (loc.ExamSchedule.EndTime >= x.ExamSchedule.StartTime && loc.ExamSchedule.EndTime <= x.ExamSchedule.EndTime)
                            )
                        )
                        .Where(x => data.Ids.ContainsKey(x.Id))
                .ToList();

                List<ExamScheduleLocation> regisLocs = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == memberId)
                    .Select(x => x.ExamScheduleLocation)
                    .Where(x => x.ExamSchedule.ExamDate == loc.ExamSchedule.ExamDate
                        && (
                                (x.ExamSchedule.StartTime >= loc.ExamSchedule.StartTime && x.ExamSchedule.StartTime <= loc.ExamSchedule.EndTime)
                                || (x.ExamSchedule.EndTime >= loc.ExamSchedule.StartTime && x.ExamSchedule.EndTime <= loc.ExamSchedule.EndTime)
                                || (loc.ExamSchedule.StartTime >= x.ExamSchedule.StartTime && loc.ExamSchedule.StartTime <= x.ExamSchedule.EndTime)
                                || (loc.ExamSchedule.EndTime >= x.ExamSchedule.StartTime && loc.ExamSchedule.EndTime <= x.ExamSchedule.EndTime)
                            )
                        )
                .ToList();

                if (locs.Count() > 0 || regisLocs.Count() > 0)
                    return ResponseJson("error", "Jadwal ujian yang dipilih berbenturan");

                List<ExamScheduleLocation> sameRegis = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == memberId)
                    .Where(x => x.ExamScheduleVerifications.LastOrDefault() == null || x.ExamScheduleVerifications.LastOrDefault().Approved == 1)
                    .Select(x => x.ExamScheduleLocation)
                    .Where(x => x.ExamSchedule.CourseId == loc.ExamSchedule.CourseId
                        && x.ExamSchedule.ExamDate.Add(x.ExamSchedule.EndTime) > current).ToList();

                if (sameRegis.Count() > 0)
                    return ResponseJson("error", "Anda sudah memiliki jadwal ujian mendatang dengan subjek ujian yang sama");

                if (loc.ExamSchedule.Users.Select(x => x.EmailIAI).Contains(memberId))
                {
                    return ResponseJson("error", "Anda tidak bisa mendaftar karena anda terdaftar sebagai korektor ujian yang didaftarkan");
                }

                if (loc.ExamScheduleLocationInvigilators.Select(x => x.User.EmailIAI).Contains(memberId))
                {
                    return ResponseJson("error", "Anda tidak bisa mendaftar karena anda terdaftar sebagai pengawas ujian yang didaftarkan");
                }
            }

            return ResponseJson("success", "Peserta bisa mendaftar ujian");
        }
        
        public async Task<int> CreateHandler(CreatePostViewModel data, Member member, int isPayment)
        {
            if (data.Ids.Where(x => x.Value).Select(x => x.Key)
                    .Where(x => examScheduleRepository.GetLocations(y => y.Id == x).FirstOrDefault()
                        .ExamSchedule.Course.Certification.Requirement == 1).Count() > 0
                && (member.ExpiredDate == null || member.ExpiredDate == "" 
                || DateTime.ParseExact(member.ExpiredDate, "yyyyMMdd", null) < DateTime.Now.Date)) return 6;

            string memberId = member.Id;

            DateTime current = DateTime.Now;

            data.Ids = data.Ids.Where(x => x.Value).ToDictionary(x => x.Key, x => x.Value);

            foreach (var item in data.Ids)
            {
                ExamScheduleLocation loc = examScheduleRepository.GetLocations(x => x.Id == item.Key).FirstOrDefault();

                List<ExamScheduleLocation> tempLocs = examScheduleRepository.GetLocations(x => x.Id != item.Key
                    && x.ExamSchedule.CourseId == loc.ExamSchedule.CourseId
                ).Where(x => data.Ids.ContainsKey(x.Id)).ToList();

                if (tempLocs.Count() > 0)
                    return 3;

                List<ExamScheduleLocation> locs = examScheduleRepository.GetLocations(x => x.Id != item.Key
                        && x.ExamSchedule.ExamDate == loc.ExamSchedule.ExamDate
                        && (
                                (x.ExamSchedule.StartTime >= loc.ExamSchedule.StartTime && x.ExamSchedule.StartTime <= loc.ExamSchedule.EndTime)
                                || (x.ExamSchedule.EndTime >= loc.ExamSchedule.StartTime && x.ExamSchedule.EndTime <= loc.ExamSchedule.EndTime)
                                || (loc.ExamSchedule.StartTime >= x.ExamSchedule.StartTime && loc.ExamSchedule.StartTime <= x.ExamSchedule.EndTime)
                                || (loc.ExamSchedule.EndTime >= x.ExamSchedule.StartTime && loc.ExamSchedule.EndTime <= x.ExamSchedule.EndTime)
                            )
                        )
                        .Where(x => data.Ids.ContainsKey(x.Id))
                .ToList();

                List<ExamScheduleLocation> regisLocs = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == memberId)
                    .Select(x => x.ExamScheduleLocation)
                    .Where(x => x.ExamSchedule.ExamDate == loc.ExamSchedule.ExamDate
                        && (
                                (x.ExamSchedule.StartTime >= loc.ExamSchedule.StartTime && x.ExamSchedule.StartTime <= loc.ExamSchedule.EndTime)
                                || (x.ExamSchedule.EndTime >= loc.ExamSchedule.StartTime && x.ExamSchedule.EndTime <= loc.ExamSchedule.EndTime)
                                || (loc.ExamSchedule.StartTime >= x.ExamSchedule.StartTime && loc.ExamSchedule.StartTime <= x.ExamSchedule.EndTime)
                                || (loc.ExamSchedule.EndTime >= x.ExamSchedule.StartTime && loc.ExamSchedule.EndTime <= x.ExamSchedule.EndTime)
                            )
                        )
                .ToList();

                if (locs.Count() > 0 || regisLocs.Count() > 0)
                    return 1;
                    //return ResponseJson("error", "Jadwal ujian yang dipilih berbenturan");

                List<ExamScheduleLocation> sameRegis = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == memberId)
                    .Where(x => x.ExamScheduleVerifications.LastOrDefault() == null || x.ExamScheduleVerifications.LastOrDefault().Approved == 1)
                    .Select(x => x.ExamScheduleLocation)
                    .Where(x => x.ExamSchedule.CourseId == loc.ExamSchedule.CourseId
                        && x.ExamSchedule.ExamDate.Add(x.ExamSchedule.EndTime) > current).ToList();

                if (sameRegis.Count() > 0)
                    return 2;
                //return ResponseJson("error", "Anda sudah memiliki jadwal ujian mendatang dengan subjek ujian yang sama");

                if (loc.ExamSchedule.Users.Select(x => x.EmailIAI).Contains(memberId))
                {
                    return 4;
                }

                if (loc.ExamScheduleLocationInvigilators.Select(x => x.User.EmailIAI).Contains(memberId))
                {
                    return 5;
                }
            }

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
                MemberId = memberId,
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
                amount += (temp.IsPacket(memberId,
                    temp.GetExamScheduleLocation(item.ExamScheduleLocationId)
                        .ExamSchedule.Course.CertificationId,
                    data.MembershipType,
                    temp.GetExamScheduleLocation(item.ExamScheduleLocationId)
                        .ExamSchedule.CourseId, examScheduleRegistration.Id) ? 0 : temp.GetPrice(data.MembershipType,
                            temp.GetExamScheduleLocation(item.ExamScheduleLocationId)
                                .ExamSchedule.CourseId,
                            memberId, examScheduleRegistration.Id));
            }

            amount = (temp.IsPacket(memberId,
                temp.GetExamScheduleLocation(examScheduleRegistration.ExamScheduleRegistrationDetails
                    .FirstOrDefault().ExamScheduleLocationId)
                    .ExamSchedule.Course.CertificationId,
                data.MembershipType, 0, examScheduleRegistration.Id) ?
                    temp.GetPacketPrice(temp.GetExamScheduleLocation(examScheduleRegistration
                        .ExamScheduleRegistrationDetails.FirstOrDefault().ExamScheduleLocationId)
                        .ExamSchedule.Course.CertificationId,
                    data.MembershipType, memberId, examScheduleRegistration.Id) + amount : amount);

            Session[Key.REGISTERED_SCHEDULE] = examScheduleRegistration;

            string kode = "";

            int examScheduleLocationId = details.FirstOrDefault().ExamScheduleLocationId;
            ExamScheduleLocation examScheduleLocation = examScheduleRepository.GetLocations(x => x.Id == examScheduleLocationId).FirstOrDefault();

            List<CertificationMember> members = certificationRepository.GetMembers(x => x.MemberId == memberId && x.CertificationId == examScheduleLocation.ExamSchedule.Course.CertificationId);
            if (members.Count() <= 0)
            {
                CertificationMember certificationMember = new CertificationMember
                {
                    CertificationId = examScheduleLocation.ExamSchedule.Course.CertificationId,
                    Date = current,
                    MemberId = memberId
                };

                kode = (certificationRepository.GetMembers(x => x.CertificationId == examScheduleLocation.ExamSchedule.Course.CertificationId).OrderBy(x => x.Date).LastOrDefault() ?? new CertificationMember() { ExamMemberId = "0/0/0" }).ExamMemberId;
                certificationMember.ExamMemberId = certificationRepository.Find(certificationMember.CertificationId).Code + "/" + current.Year + "/" + (int.Parse(kode.Split('/')[2]) + 1);
                kode = certificationMember.ExamMemberId;

                certificationRepository.AddMember(certificationMember);
            }
            else
            {
                int certificationId = examScheduleLocation.ExamSchedule.Course.CertificationId;
                CertificationMember cm = certificationRepository.GetMembers(x => x.MemberId == memberId && x.CertificationId == certificationId).LastOrDefault();

                kode = cm.ExamMemberId;

                // jika setelah 2 tahun ganti exammemberid
                if (cm.Date.AddYears(examScheduleLocation.ExamSchedule.Course.Certification.Duration).Date < DateTime.Now.Date)
                {
                    CertificationMember certificationMember = new CertificationMember
                    {
                        CertificationId = examScheduleLocation.ExamSchedule.Course.CertificationId,
                        Date = current,
                        MemberId = memberId
                    };

                    kode = (certificationRepository.GetMembers(x => x.CertificationId == examScheduleLocation.ExamSchedule.Course.CertificationId).OrderBy(x => x.Date).LastOrDefault() ?? new CertificationMember() { ExamMemberId = "0/0/0" }).ExamMemberId;
                    certificationMember.ExamMemberId = certificationRepository.Find(certificationMember.CertificationId).Code + "/" + current.Year + "/" + (int.Parse(kode.Split('/')[2]) + 1);
                    kode = certificationMember.ExamMemberId;

                    certificationRepository.AddMember(certificationMember);
                }
            }

            Member m = await memberWebService.GetMember(Request, memberId);

            if (isPayment == 1 && amount > 0)
            {
                await paymentWebService.AddPayment(Request, examScheduleRegistrationRepository.Find(examScheduleRegistration.Id), amount, m, kode);
            }

            if (amount > 0 && temp.IsPacket(memberId,
                temp.GetExamScheduleLocation(examScheduleRegistration.ExamScheduleRegistrationDetails
                    .FirstOrDefault().ExamScheduleLocationId)
                    .ExamSchedule.Course.CertificationId,
                data.MembershipType, 0, examScheduleRegistration.Id))
            {
                examScheduleRegistration.PacketPayment = 1;
                examScheduleRegistrationRepository.Update(examScheduleRegistration);
            }

            return 0;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Member")]
        public async Task<ActionResult> Create(CreatePostViewModel data)
        {
            if (ModelState.IsValid)
            {
                int result = await CreateHandler(data, Member(), 1);
                if (result == 1)
                    return ResponseJson("error", "Jadwal ujian yang dipilih berbenturan");
                else if (result == 2)
                    return ResponseJson("error", "Anda sudah memiliki jadwal ujian mendatang dengan subjek ujian yang sama");
                else if (result == 3)
                    return ResponseJson("error", "Anda tidak bisa mendaftar lebih dari 1 jadwal untuk subjek ujian yang sama");
                else if (result == 4)
                    return ResponseJson("error", "Anda tidak bisa mendaftar karena anda terdaftar sebagai korektor ujian yang didaftarkan");
                else if (result == 5)
                    return ResponseJson("error", "Anda tidak bisa mendaftar karena anda terdaftar sebagai pengawas ujian yang didaftarkan");
                else if (result == 6)
                    return ResponseJson("error", "Anda tidak bisa mendaftar karena anda bukan merupakan anggota aktif");
            }

            return ResponseJson("successAndRedirect", "Registrasi ujian telah disimpan", Url.Action("Detail"));
        }

        [AuthorizeUser(Type = "Member")]
        public async Task<ActionResult> Detail()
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
                    Regions = await regionRepository.Get(Request),
                    Request = Request
                };
                
                int examScheduleLocationId = data.Registration.ExamScheduleRegistrationDetails
                        .FirstOrDefault().ExamScheduleLocationId;
                ExamScheduleLocation loc = examScheduleRepository.GetLocations(x => x.Id == examScheduleLocationId).FirstOrDefault();
                string memberId = Member().Id;
                data.ExamMemberId = certificationRepository.GetMembers(x => x.MemberId == memberId && x.CertificationId == loc.ExamSchedule
                        .Course.CertificationId).LastOrDefault().ExamMemberId;

                await data.GetPaymentStatus(data.Registration.ExamScheduleRegistrationDetails.ToList());

                return View(data);
            }

        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Member")]
        public async Task<ActionResult> Previewed(int id, int periodId)
        {
            Member temp = await memberWebService.GetMember(Request, Member().EmailIAI);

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
                return ResponseJson("error", "Anda tidak memiliki jadwal ujian yang sudah diterima");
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

            string image = data.ExamScheduleRegistrations.FirstOrDefault().ExamScheduleLocation.ExamSchedule.Course.Certification.Image;

            Session["Certification Image"] = (image == null || image == "") ? "/Content/Images/ikatan-akuntansi-indonesia.png" : ("/Files/" + image);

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
        public async Task<ActionResult> Verification()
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

                await data.GetPaymentStatus(data.ExamScheduleRegistrations);

                Session[Key.SEARCH_REGISTRATION] = null;

                data.Members = new List<Models.Member>();
                foreach (var item in data.ExamScheduleRegistrations.ToList())
                {
                    data.Members.Add(await data.GetMemberIn(item.ExamScheduleRegistration.MemberId));
                }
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
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Verification(VerificationPostViewModel data)
        {
            bool isPast = false;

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

                if (detail.ExamScheduleLocation.ExamSchedule.ExamDate.Date.Add(detail.ExamScheduleLocation.ExamSchedule.StartTime) <= DateTime.Now)
                {
                    isPast = true;
                    continue;
                }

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
                    CaseSetting caseSetting = caseSettingRepository.Get(x => x.CourseId == item && x.ValidTo == null).FirstOrDefault();

                    if (caseSetting == null)
                        continue;

                    foreach (var it in examScheduleVerification.ExamScheduleRegistrationDetails.Where(x => x.ExamScheduleLocation.ExamSchedule.CourseId == item).ToList())
                    {
                        GenerateExamCaseNew(caseSetting, examSchedules.Where(x => x.CourseId == item && x.ExamDate.Date.Add(x.StartTime) >= DateTime.Now).ToList(), it.Id);
                    }

                    //GenerateExamCase(caseSetting, examSchedules.Where(x => x.CourseId == item && x.ExamDate.Date.Add(x.StartTime) >= DateTime.Now).ToList());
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
                content = content.Replace("{NOTES}", examScheduleVerification.Description);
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

            if (isPast)
                return ResponseJson("successAndRedirect", "Persetujuan registrasi ujian telah disimpan, beberapa gagal karena ujian sudah dimulai", Url.Action("Verification"));
            else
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
        public int GenerateExamCase(CaseSetting data, List<ExamSchedule> examschedules, int detailId)
        {
            List<ExamCase> caseToAdd = new List<ExamCase>();
            
            DateTime today = DateTime.Now.Date;
            DateTime todayTime = DateTime.Now;

            foreach (var item in examschedules)
            {
                List<ExamCase> removed = examCaseRepository.Get(x => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.Id == item.Id
                    && x.ExamScheduleRegistrationDetailId == detailId
                ).ToList();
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
                                            .Where(x => x.ExamCases.Select(y => y.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule).Distinct().Count() < (x.Duration ?? 0))
                                            .ToList();

            foreach (var i in examschedules.ToList())
            {
                foreach (var j in i.ExamScheduleLocations.SelectMany(x => x.ExamScheduleRegistrationDetails).Where(x => x.Id == detailId).ToList())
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
                                    ExamScheduleRegistrationDetailId = j.Id,
                                    GeneratedAt = todayTime
                                });

                                tempCases.Remove(c);
                            }
                        }
                    }
                }
            }

            todayTime = DateTime.Now;
            foreach (var item in caseToAdd)
            {
                item.GeneratedAt = todayTime;
            }

            examCaseRepository.Add(caseToAdd);

            return 0;
        }

        [AuthorizeUser(Type = "Admin")]
        public int GenerateExamCaseNew(CaseSetting data, List<ExamSchedule> examschedules, int detailId)
        {
            List<ExamCase> caseAll = new List<ExamCase>();

            DateTime today = DateTime.Now.Date;
            DateTime todayTime = DateTime.Now;

            foreach (var item in examschedules)
            {
                List<ExamCase> removed = examCaseRepository.Get(x => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.Id == item.Id
                    && x.ExamScheduleRegistrationDetailId == detailId
                ).ToList();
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
                                            .Where(x => x.ExamCases.Select(y => y.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule).Distinct().Count() < (x.Duration ?? 0))
                                            .ToList();

            foreach (var i in examschedules.ToList())
            {
                foreach (var j in i.ExamScheduleLocations.SelectMany(x => x.ExamScheduleRegistrationDetails).Where(x => x.Id == detailId).ToList())
                {
                    List<ExamCase> caseToAdd = new List<ExamCase>();
                    List<Case> tempCases = new List<Case>(cases);

                    int length = data.CaseSettingDetails.Count();
                    for(int ki = 0; ki < length; ki++)
                    {
                        CaseSettingDetail k = data.CaseSettingDetails.ElementAt(ki);
                        int caseNeedCount = k.CaseSettingDetailDifficulties.Sum(x => x.CaseCount);

                        for (int m = 0; m < caseNeedCount; m++)
                        {
                            List<Case> temp = tempCases
                                .Where(x => x.CaseMakerDetail.CaseMaking.CaseTypeId == k.CaseTypeId).ToList();

                            int count = temp.Select(x => x.SyllabusSubMaterial.Syllabu).Distinct().Count();
                            if (count <= 0) return -1;

                            Syllabu syllabus = temp.Select(x => x.SyllabusSubMaterial.Syllabu).Distinct().OrderBy(x => x.Id).ElementAt(m % count);

                            count = temp.Select(x => x.SyllabusSubMaterial).Where(x => x.SyllabusId == syllabus.Id).Distinct().Count();
                            if (count <= 0) return -1;

                            int syllabus_idx = rand.Next(count);
                            int subMaterialId = temp.Select(x => x.SyllabusSubMaterial).Where(x => x.SyllabusId == syllabus.Id).Distinct().ElementAt(syllabus_idx).Id;

                            List<Case> specCase = temp.Where(x => x.SyllabusSubMaterialId == subMaterialId).ToList();
                            if (specCase.Count <= 0) return -1;

                            specCase = specCase
                                    .Select(x => GetParent(x))
                                    .Distinct().ToList();

                            List<Case> tempSpecCase = specCase
                                    .Select(x => new
                                    {
                                        Case = x,
                                        Counts = BundleCount(x),
                                    })
                                    .Where(x =>
                                        x.Counts[0] <= Needs(k, 108, caseToAdd)
                                        && x.Counts[1] <= Needs(k, 109, caseToAdd)
                                        && x.Counts[2] <= Needs(k, 110, caseToAdd)
                                    )
                                    .Select(x => x.Case).ToList();

                            bool suitable = false;
                            if (tempSpecCase.Count() > 0) {
                                specCase = tempSpecCase;
                                suitable = true;
                            }

                            int idx = rand.Next(specCase.Count);
                            Case c = specCase.ElementAt(idx);

                            if (suitable)
                            {
                                caseToAdd.AddRange(GetBundle(c, j.Id, todayTime));
                            }
                            else
                            {
                                List<ExamCase> tempCaseToAdd = caseToAdd
                                    .Select(x => new
                                    {
                                        ExamCase = x,
                                        Case = caseRepository.Find(x.CaseId)
                                    })
                                    .Where(x => GetParent(x.Case).Case1 != null && GetParent(x.Case).Case1.Count() > 0)
                                    .Select(x => x.ExamCase)
                                    .ToList();

                                tempSpecCase = specCase
                                        .Select(x => new
                                        {
                                            Case = x,
                                            Counts = BundleCount(x),
                                        })
                                        .Where(x =>
                                            x.Counts[0] <= Needs(k, 108, tempCaseToAdd)
                                            && x.Counts[1] <= Needs(k, 109, tempCaseToAdd)
                                            && x.Counts[2] <= Needs(k, 110, tempCaseToAdd)
                                        )
                                        .Select(x => x.Case).ToList();

                                suitable = false;
                                if (tempSpecCase.Count() > 0)
                                {
                                    specCase = tempSpecCase;
                                    suitable = true;
                                }

                                idx = rand.Next(specCase.Count);
                                c = specCase.ElementAt(idx);

                                if (suitable)
                                {
                                    caseToAdd.AddRange(GetBundle(c, j.Id, todayTime));

                                    int easy = Over(k, 108, caseToAdd);
                                    List<ExamCase> removeCase = caseToAdd
                                        .Select(x => new
                                        {
                                            ExamCase = x,
                                            Case = caseRepository.Find(x.CaseId)
                                        })
                                        .Where(x => GetParent(x.Case).Case1 == null || GetParent(x.Case).Case1.Count() <= 0)
                                        .Where(x => x.Case.CaseDifficultyId == 108)
                                        .Select(x => x.ExamCase)
                                        .Take(easy)
                                        .ToList();

                                    foreach (var item in removeCase)
                                    {
                                        caseToAdd.Remove(item);
                                        tempCases.Add(caseRepository.Find(item.CaseId));
                                    }

                                    int medium = Over(k, 109, caseToAdd);
                                    removeCase = caseToAdd
                                        .Select(x => new
                                        {
                                            ExamCase = x,
                                            Case = caseRepository.Find(x.CaseId)
                                        })
                                        .Where(x => GetParent(x.Case).Case1 == null || GetParent(x.Case).Case1.Count() <= 0)
                                        .Where(x => x.Case.CaseDifficultyId == 109)
                                        .Select(x => x.ExamCase)
                                        .Take(medium)
                                        .ToList();

                                    foreach (var item in removeCase)
                                    {
                                        caseToAdd.Remove(item);
                                        tempCases.Add(caseRepository.Find(item.CaseId));
                                    }

                                    int hard = Over(k, 110, caseToAdd);
                                    removeCase = caseToAdd
                                        .Select(x => new
                                        {
                                            ExamCase = x,
                                            Case = caseRepository.Find(x.CaseId)
                                        })
                                        .Where(x => GetParent(x.Case).Case1 == null || GetParent(x.Case).Case1.Count() <= 0)
                                        .Where(x => x.Case.CaseDifficultyId == 110)
                                        .Select(x => x.ExamCase)
                                        .Take(hard)
                                        .ToList();

                                    foreach (var item in removeCase)
                                    {
                                        caseToAdd.Remove(item);
                                        tempCases.Add(caseRepository.Find(item.CaseId));
                                    }
                                }
                                else
                                {
                                    List<ExamCase> all = GetBundle(c, j.Id, todayTime);
                                    List<ExamCase> easy = all.Where(x => x.Case.CaseDifficultyId == 108).Take(Needs(k, 108, caseToAdd)).ToList();
                                    List<ExamCase> medium = all.Where(x => x.Case.CaseDifficultyId == 109).Take(Needs(k, 109, caseToAdd)).ToList();
                                    List<ExamCase> hard = all.Where(x => x.Case.CaseDifficultyId == 110).Take(Needs(k, 110, caseToAdd)).ToList();

                                    caseToAdd.AddRange(easy);
                                    caseToAdd.AddRange(medium);
                                    caseToAdd.AddRange(hard);
                                }
                            }

                            m = caseToAdd.Where(x => caseRepository.Find(x.CaseId).CaseMakerDetail.CaseMaking.CaseTypeId == k.CaseTypeId).Count();
                            m--;

                            foreach (var item in caseToAdd)
                            {
                                Case cRemove = tempCases.Where(x => x.Id == item.CaseId).FirstOrDefault();
                                if (cRemove != null)
                                    tempCases.Remove(cRemove);
                            }
                        }
                    }
                    caseAll.AddRange(caseToAdd);
                }
            }

            todayTime = DateTime.Now;
            foreach (var item in caseAll)
            {
                item.GeneratedAt = todayTime;
            }

            examCaseRepository.Add(caseAll);

            return 0;
        }

        [AuthorizeUser(Type = "Admin")]
        private int Over(CaseSettingDetail detail, int difficultyId, List<ExamCase> caseToAdd)
        {
            CaseSettingDetailDifficulty temp = detail.CaseSettingDetailDifficulties.Where(y => y.CaseDifficultyId == difficultyId).FirstOrDefault();
            int needs = temp == null ? 0 : temp.CaseCount;
            int exists = caseToAdd
                .Select(x => caseRepository.Find(x.CaseId))
                .Where(x => x.CaseDifficultyId == difficultyId
                && x.CaseMakerDetail.CaseMaking.CaseTypeId == detail.CaseTypeId).Count();

            return exists - needs < 0 ? 0 : exists - needs;
        }

        [AuthorizeUser(Type = "Admin")]
        private int Needs(CaseSettingDetail detail, int difficultyId, List<ExamCase> caseToAdd)
        {
            CaseSettingDetailDifficulty temp = detail.CaseSettingDetailDifficulties.Where(y => y.CaseDifficultyId == difficultyId).FirstOrDefault();
            int needs = temp == null ? 0 : temp.CaseCount;
            int exists = caseToAdd
                .Select(x => caseRepository.Find(x.CaseId))
                .Where(x => x.CaseDifficultyId == difficultyId
                && x.CaseMakerDetail.CaseMaking.CaseTypeId == detail.CaseTypeId).Count();

            return needs - exists < 0 ? 0 : needs - exists;
        }

        [AuthorizeUser(Type = "Admin")]
        private List<ExamCase> GetBundle(Case c, int regisDetailId, DateTime todayTime)
        {
            List<ExamCase> temp = new List<ExamCase>();
            temp.Add(new ExamCase
            {
                CaseId = c.Id,
                ExamScheduleRegistrationDetailId = regisDetailId,
                GeneratedAt = todayTime
            });

            foreach (var item in c.Case1)
            {
                temp.AddRange(GetBundle(item, regisDetailId, todayTime));
            }

            return temp;
        }

        [AuthorizeUser(Type = "Admin")]
        private Case GetParent(Case c)
        {
            if (c.Case2 == null)
                return c;

            return GetParent(c.Case2);
        }

        [AuthorizeUser(Type = "Admin")]
        private int[] BundleCount(Case cas)
        {
            int[] count = new int[] { 0, 0, 0 };
            count[cas.CaseDifficultyId - 108] += 1;

            foreach (var c in cas.Case1)
            {
                int[] result = BundleCount(c);
                for (int i = 0; i < 3; i++)
                {
                    count[i] += result[i];
                }
            }

            return count;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public async Task<ActionResult> RegisterByAdmin(string data, int locationId)
        {
            string response = "";
            string responseOri = "";

            string[] members = data.Split('\n');

            foreach (var member in members)
            {
                string[] detail = member.Split(',');

                if (detail.Count() != 3 || detail[0] == null || detail[1] == null || detail[2] == null
                    || detail[0].Trim() == "" || detail[1].Trim() == "" || detail[2].Trim() == "")
                {
                    if (detail.Count() != 5 || detail[0] == null || detail[1] == null || detail[2] == null || detail[3] == null || detail[4] == null
                    || detail[0].Trim() == "" || detail[1].Trim() == "" || detail[2].Trim() == "" || detail[3].Trim() == "" || detail[4].Trim() == "")
                    {
                        response += member + " --- " + "Terdapat kesalahan format data yang dimasukan</br>";
                        responseOri += member + "\n";
                        continue;
                    }
                }

                string memberId = detail[0].Trim();
                Member m = await memberWebService.GetMember(Request, memberId);
                if (m.EmailIAI == null || m.EmailIAI == "")
                {
                    response += member + " --- " + "Member belum terdaftar di membership</br>";
                    responseOri += member + "\n";
                    continue;
                }

                string temp = detail[1].Trim().ToLower();
                //MembershipType membershipType = membershipTypeRepository.Get(x => x.Name.ToLower() == temp).FirstOrDefault();
                CertificationMembershipType certificationMembershipType = examScheduleRepository.GetLocations(x => x.Id == locationId).FirstOrDefault().ExamSchedule.Course.Certification.CertificationMembershipTypes.Where(x => x.MembershipType.Name.ToLower() == temp).FirstOrDefault();

                if (certificationMembershipType == null)
                {
                    response += member + " ---- " + "Jenis kepesertaan tidak ditemukan</br>";
                    responseOri += member + "\n";
                    continue;
                }
                else if (certificationMembershipType.MembershipType == null)
                {
                    response += member + " ---- " + "Jenis kepesertaan tidak ditemukan</br>";
                    responseOri += member + "\n";
                    continue;
                }

                int membershipTypeId = certificationMembershipType.MembershipTypeId;

                int isPayment = 0;
                if (!Int32.TryParse(detail[2].Trim(), out isPayment))
                {
                    response += member + " --- " + "Terdapat kesalahan format data yang dimasukan</br>";
                    responseOri += member + "\n";
                    continue;
                }

                CreatePostViewModel dataPost = new CreatePostViewModel();
                dataPost.Agreement = true;
                dataPost.Ids = new Dictionary<int, bool>();
                dataPost.Ids.Add(locationId, true);
                dataPost.MembershipType = membershipTypeId;

                Member memberData = await memberWebService.GetMember(Request, memberId);

                int result = await CreateHandler(dataPost, memberData, isPayment);
                if (result == 1)
                {
                    response += member + " --- " + "Jadwal ujian yang dipilih berbenturan</br>";
                    responseOri += member + "\n";
                    continue;
                }
                else if (result == 2)
                {
                    response += member + " --- " + "Jadwal ujian yang diregister memiliki subjek ujian yang sama</br>";
                    responseOri += member + "\n";
                    continue;
                }
                else if (result == 3)
                {
                    response += member + " --- " + "Jadwal ujian yang diregister lebih dari 1 untuk subjek ujian yang sama</br>";
                    responseOri += member + "\n";
                    continue;
                }
                else if (result == 4)
                {
                    response += member + " --- " + "Tidak bisa mendaftarkan korektor sebagai peserta</br>";
                    responseOri += member + "\n";
                    continue;
                }
                else if (result == 5)
                {
                    response += member + " --- " + "Tidak bisa mendaftarkan pengawas sebagai peserta</br>";
                    responseOri += member + "\n";
                    continue;
                }

                if (detail.Count() != 5) continue;

                int realScore = 0;
                if (!Int32.TryParse(detail[3].Trim(), out realScore))
                {
                    response += member + " --- " + "Terdapat kesalahan format data yang dimasukan</br>";
                    responseOri += member + "\n";
                    continue;
                }
                else if (realScore < 0 || realScore > 100)
                {
                    response += member + " --- " + "Terdapat kesalahan format data yang dimasukan</br>";
                    responseOri += member + "\n";
                    continue;
                }

                int isPass = 0;
                if (!Int32.TryParse(detail[4].Trim(), out isPass))
                {
                    response += member + " --- " + "Terdapat kesalahan format data yang dimasukan</br>";
                    responseOri += member + "\n";
                    continue;
                }
                else if (isPass != 1 && isPass != 0)
                {
                    response += member + " --- " + "Terdapat kesalahan format data yang dimasukan</br>";
                    responseOri += member + "\n";
                    continue;
                }

                ExamScheduleRegistrationDetail examScheduleRegistrationDetail = examScheduleRegistrationRepository
                    .GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == memberId
                        && x.ExamScheduleRegistration.MembershipTypeId == certificationMembershipType.MembershipTypeId
                        && x.ExamScheduleLocationId == locationId
                    ).FirstOrDefault();

                ExamScheduleVerification examScheduleVerification = new ExamScheduleVerification
                {
                    Approved = 1,
                    Date = DateTime.Now,
                    Description = "Register By Admin",
                    UserId = 21,
                };
                examScheduleVerification.ExamScheduleRegistrationDetails.Add(examScheduleRegistrationDetail);
                examScheduleRegistrationRepository.AddVerification(examScheduleVerification);

                ExamResultVerification examResultVerification = new ExamResultVerification
                {
                    Approved = 1,
                    Date = DateTime.Now,
                    UserId = 21,
                };
                examResultVerification.ExamResultVerificationDetails.Add(new ExamResultVerificationDetail
                {
                    ExamScheduleRegistrationDetailId = examScheduleRegistrationDetail.Id
                });
                examScoreRepository.AddVerification(examResultVerification);

                Yudisium yudisium = new Yudisium
                {
                    Approved = 1,
                    Date = DateTime.Now,
                    UserId = 21,
                };
                yudisium.ExamScheduleRegistrationDetails.Add(examScheduleRegistrationDetail);
                yudisiumRepository.Add(yudisium);

                ExamResult examResult = new ExamResult
                {
                    ExamScheduleRegistrationDetailId = examScheduleRegistrationDetail.Id,
                    IsPass = isPass,
                    TotalScore = realScore,
                    TransferDate = DateTime.Now,
                };
                examResultRepository.Add(examResult);
            }

            return ResponseJson("success", JsonSerialize(new
            {
                value = responseOri,
                error = response
            }));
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

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type="Admin")]
        public ActionResult Cancel(int detailId)
        {
            ExamScheduleRegistrationDetail detail = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.Id == detailId).FirstOrDefault();

            if (detail != null)
            {
                if (detail.ExamCorrectors.Count() > 0 || detail.ExamResults.Count() > 0 || detail.ExamResultVerificationDetails.Count() > 0 || detail.Yudisiums.Count() > 0)
                {
                    return ResponseJson("error", "Registrasi ujian tidak dapat dibatalkan karena nilai sudah diproses");
                }
                else if (detail.ExamLogs.Count() > 0)
                {
                    return ResponseJson("error", "Registrasi ujian tidak dapat dibatalkan karena ujian sudah diproses");
                }
                int scheduleId = detail.ExamScheduleLocation.ExamScheduleId;

                foreach (var item in detail.ExamCases.ToList())
                {
                    examCaseRepository.Delete(item);
                }

                foreach (var item in detail.ExamScheduleVerifications.ToList())
                {
                    examScheduleRegistrationRepository.RemoveVerification(item);
                }

                ExamScheduleRegistration registration = detail.ExamScheduleRegistration;

                examScheduleRegistrationRepository.RemoveRegistrationDetail(detail);

                if (registration.ExamScheduleRegistrationDetails.Count() <= 0)
                {
                    examScheduleRegistrationRepository.Delete(registration);
                }

                return ResponseJson("successAndRedirect", "Registrasi ujian sudah dibatalkan", Url.Action("Detail", "ExamSchedule") + "?id=" + scheduleId);
            }

            return ResponseJson("error", "Registrasi ujian tidak ditemukan");
        }
    }
}