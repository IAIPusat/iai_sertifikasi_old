using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Extensions;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.ExamReport;
using IAICertification.WebServices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using static IAICertification.Extensions.Enums;

namespace IAICertification.Controllers
{
    public class ExamReportController : BaseController
    {
        private CertificationRepository certificationRepository;
        private ExamReportRepository examReportRepository;
        private ExamScheduleRepository examScheduleRepository;
        private RegionWebService regionWebService;
        private MemberWebService memberWebService;

        public ExamReportController()
        {
            certificationRepository = CertificationRepository.GetInstance();
            examReportRepository = ExamReportRepository.GetInstance();
            examScheduleRepository = ExamScheduleRepository.GetInstance();
            regionWebService = RegionWebService.GetInstance();
            memberWebService = MemberWebService.GetInstance();
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult Tracking()
        {
            TrackingViewModel data = new TrackingViewModel
            {
                Certifications = certificationRepository.Get(),
            };

            if (Session[Key.REPORT_TRACKING] != null)
            {
                data.ExamSchedules = (List<ExamSchedule>)Session[Key.REPORT_TRACKING];

                if (Session[Key.REPORT_TRACKING_SEARCH] != null)
                {
                    TrackingPostViewModel temp = (TrackingPostViewModel)Session[Key.REPORT_TRACKING_SEARCH];
                    TempData["Certification"] = temp.CertificationId;
                    TempData["Course"] = temp.CourseId;
                    TempData["Period"] = temp.PeriodId;
                    TempData["StartDate"] = temp.StartDate.HasValue ? temp.StartDate.Value.ToShortDateString() : "";
                    TempData["EndDate"] = temp.EndDate.HasValue ? temp.EndDate.Value.ToShortDateString() : "";
                }
            }

            return View(data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Tracking(TrackingPostViewModel temp)
        {
            Session[Key.REPORT_TRACKING] = examScheduleRepository.Get(x =>
                 (temp.CertificationId == 0 ? true : temp.CertificationId == x.Course.CertificationId) &&
                 (temp.CourseId == 0 ? true : temp.CourseId == x.CourseId) &&
                 (temp.PeriodId == 0 ? true : temp.PeriodId == x.PeriodId) &&
                (temp.StartDate == null ? true : x.ExamDate >= temp.StartDate) &&
                (temp.EndDate == null ? true : x.ExamDate <= temp.EndDate)
            ).ToList();

            Session[Key.REPORT_TRACKING_SEARCH] = temp;

            return RedirectToAction("Tracking");
        }

        public async Task<ActionResult> Download(int id)
        {
            ExamSchedule examSchedule = examScheduleRepository.Find(id);

            List<ExamScheduleRegistrationDetail> detail = examSchedule.ExamScheduleLocations.SelectMany(x => x.ExamScheduleRegistrationDetails).ToList();

            var temp = detail.Select(async x => new
            {
                Sertifikasi = x.ExamScheduleLocation.ExamSchedule.Course.Certification.Name,
                Tanggal_Ujian = x.ExamScheduleLocation.ExamSchedule.ExamDate.ToShortDateString(),
                Waktu_Ujian = x.ExamScheduleLocation.ExamSchedule.StartTime.ToTime() + " - " + x.ExamScheduleLocation.ExamSchedule.EndTime.ToTime(),
                Subjek_Ujian = x.ExamScheduleLocation.ExamSchedule.Course.Name,
                Wilayah = (await regionWebService.GetRegion(Request)).Where(y => y.Id == x.ExamScheduleLocation.Location.RegionId).FirstOrDefault().Name,
                Lokasi_Ujian = x.ExamScheduleLocation.Location.Name,
                Berita_Acara = x.ExamScheduleLocation.ExamScheduleLocationInvigilators.Select(y => new
                {
                    Nama = y.ExamReport == null ? "" : y.ExamReport.User.Username,
                    Deskripsi = y.ExamReport == null ? "" : y.ExamReport.Description
                }).ToList(),
                EmailIAI = x.ExamScheduleRegistration.MemberId,
                No_Anggota = (await memberWebService.GetMember(Request, x.ExamScheduleRegistration.MemberId)).MemberId,
                Nama = (await memberWebService.GetMember(Request, x.ExamScheduleRegistration.MemberId)).Name,
                Status = x.ExamLogs != null && x.ExamLogs.Count() > 0 ? "Hadir" : "Tidak Hadir",
            }).ToList();

            List<object> temps = new List<object>();
            foreach (var item in temp)
            {
                temps.Add(await item);
            }

            return ResponseJson("success", JsonSerialize(temps));
        }

        [AuthorizeUser(Type = "Admin")]
        private List<ExamScheduleLocationInvigilator> GetInvigilatorByUserId(int? id)
        {
            if (id.HasValue)
                return examScheduleRepository.GetInvigilators(x => x.UserId == id.Value);

            return examScheduleRepository.GetInvigilators(x => true);
        }

        [AuthorizeUser (Type = "Tutor")]
        public ActionResult Index()
        {
            var user = (User)Session[Key.USER];
            var data = new IndexViewModel
            {
                Invigilators = GetInvigilatorByUserId(user.Id)
            };

            return View(data);
        }

        [AuthorizeUser(Type = "Tutor")]
        public ActionResult Create(int? id)
        {
            User user = (User)Session[Key.USER];

            List<ExamScheduleLocationInvigilator> examLocations = GetInvigilatorByUserId(user.Id)
                .Where(esl => esl.ExamReport == null
                            && esl.ExamScheduleLocation.ExamSchedule.ExamDate.AddMinutes(esl.ExamScheduleLocation.ExamSchedule.EndTime.TotalMinutes) <= DateTime.Now
                            && esl.ExamScheduleLocation.ExamSchedule.ExamDate.Date == DateTime.Now.Date)
                .ToList();
            var data = new CreateViewModel();

            if (examLocations.Count == 0)
                return View(data);

            data = new CreateViewModel
            {
                certifications = examLocations.Select(x => x.ExamScheduleLocation.ExamSchedule.Course.Certification).ToList(),
                Invigilators = examLocations
            };

            return View(data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Tutor")]
        public ActionResult Create(ExamReport data)
        {
            var user = (User)Session[Key.USER];

            var examLocation = examScheduleRepository.GetLocations(x => x.Id == data.ExamScheduleLocationId).FirstOrDefault();

            var listExamLogs = examLocation.ExamScheduleRegistrationDetails
                .SelectMany(rd => rd.ExamLogs)
                .Where(x => x.StatusId == 3)
                .Select(rd => new ExamLog
                {
                    ExamScheduleRegistrationDetailId = rd.ExamScheduleRegistrationDetailId,
                    StatusId = rd.StatusId,
                    Time = rd.Time,
                    ExamScheduleRegistrationDetail = new ExamScheduleRegistrationDetail
                    {
                        ExamScheduleRegistration = new ExamScheduleRegistration
                        {
                            MemberId = rd.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId
                        }
                    }
                }).ToList();

            var dictExamLogs = listExamLogs.Select(x => x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId)
                                        .Distinct()
                                        .ToDictionary(rd => rd, rd => listExamLogs.Where(x => x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == rd).ToList());

            var details = JsonSerialize(dictExamLogs);

            data.Details = details;
            data.UserId = user.Id;

            examReportRepository.Add(data);

            return ResponseJson("successAndRedirect", "Berita acara ujian berhasil disimpan", Url.Action("Index"));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Tutor")]
        public async Task<ActionResult> GetDetail(int examLocationId)
        {
            var location = examScheduleRepository.GetLocations(x => x.Id == examLocationId).FirstOrDefault();
            var memberIds = location.ExamScheduleRegistrationDetails.Select(rd => rd.ExamScheduleRegistration.MemberId).Distinct().ToList();
            var members = new List<Member>();

            var ids = memberIds.Distinct().ToList();

            if (ids.Count > 0)
            {
                var memberList = new List<Member>();
                foreach (var id in ids.ToList())
                {
                    memberList.Add(await memberWebService.GetMember(Request, id));
                }
                //ids.ForEach(id =>
                //{
                //    memberList.Add(api.GetMember(Request, id));
                //});
                members = memberList;
            }

            var tempDetails = location.ExamScheduleRegistrationDetails.Select(async x =>
                        new
                        {
                            (await memberWebService.GetMember(Request, x.ExamScheduleRegistration.MemberId)).MemberId,
                            x.ExamScheduleRegistrationId,
                            EmailIAI = x.ExamScheduleRegistration.MemberId,
                            MembershipType = x.ExamScheduleRegistration.MembershipType.Name,
                            Status = x.ExamLogs.Count() > 0 ? "Hadir" : "Tidak Hadir"
                        }).ToList();

            List<object> details = new List<object>();
            foreach (var item in tempDetails)
            {
                details.Add(await item);
            }

            var temp = new
            {
                Certification = location.ExamSchedule.Course.Certification.Name,
                Course = location.ExamSchedule.Course.Name,
                ExamSchedule = new
                {
                    ExamDate = location.GetStartDateTime().ToShortDateString(),
                    StartTime = location.GetStartDateTime().TimeOfDay.ToTime(),
                    EndTime = location.GetEndDateTime().TimeOfDay.ToTime()
                },
                Location = location.Location.Name,
                ExamScheduleRegistrationDetails = details,
                members = members.ToDictionary(m => m.Id, m => m),
                Region = (await regionWebService.GetRegion(Request)).Where(x => x.Id == location.Location.RegionId).FirstOrDefault().Name
            };

            string data = JsonSerialize(temp);
            return ResponseJson("success", data);
        }
    }
}