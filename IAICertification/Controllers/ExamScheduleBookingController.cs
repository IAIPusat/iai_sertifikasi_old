using System;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.ExamScheduleRegistration;
using IAICertification.ViewModels.ExamScheduleBooking;

namespace IAICertification.Controllers
{
    [AuthorizeUser(Type = "Member")]
    public class ExamScheduleBookingController : BaseController
    {
        private IQueryable<ExamScheduleLocation> OpenLocations(string memberId, DateTime now)
        {
            var db = DatabaseRepository.GetInstance();
            var registrations = db.ExamScheduleRegistrationDetails
                .Where(x => x.ExamScheduleRegistration.MemberId == memberId);
            return db.ExamScheduleLocations.AsNoTracking().Where(x =>
                !x.ExamSchedule.IsBookingClosed && x.ExamSchedule.ExamDate > now
                && !x.ExamScheduleRegistrationDetails.Any(y => y.ExamScheduleRegistration.MemberId == memberId)
                && !registrations.Any(y => y.ExamScheduleLocation.ExamSchedule.CourseId == x.ExamSchedule.CourseId
                    && y.ExamScheduleLocation.ExamSchedule.ExamDate >= now));
        }

        public ActionResult Index()
        {
            return View();
        }

        [HttpGet]
        public async Task<ActionResult> Review(int locationId, int membershipTypeId)
        {
            var member = (Member)Session[Key.MEMBER];
            var location = await OpenLocations(member.Id, DateTime.Now)
                .Where(x => x.Id == locationId && x.ExamSchedule.Course.Certification.CertificationMembershipTypes
                    .Any(m => m.MembershipTypeId == membershipTypeId))
                .Select(x => new
                {
                    x.Id, Location = x.Location.Name, x.ExamSchedule.ExamDate,
                    x.ExamSchedule.StartTime, x.ExamSchedule.EndTime,
                    Course = x.ExamSchedule.Course.Name,
                    CertificationId = x.ExamSchedule.Course.CertificationId,
                    Certification = x.ExamSchedule.Course.Certification.Name,
                    Agreement = x.ExamSchedule.Course.Certification.Agreement
                }).FirstOrDefaultAsync();
            if (location == null)
            {
                TempData["BookingError"] = "Jadwal atau jenis kepesertaan tidak tersedia.";
                return RedirectToAction("Index");
            }
            var membership = await DatabaseRepository.GetInstance().MembershipTypes.AsNoTracking()
                .Where(x => x.Id == membershipTypeId).Select(x => x.Name).FirstOrDefaultAsync();
            return View(new ReviewViewModel
            {
                LocationId = location.Id, MembershipTypeId = membershipTypeId,
                CertificationId = location.CertificationId, Certification = location.Certification,
                Course = location.Course, Location = location.Location, MembershipType = membership,
                ExamDate = location.ExamDate, StartTime = location.StartTime, EndTime = location.EndTime,
                Agreement = HttpUtility.HtmlDecode(location.Agreement ?? "")
            });
        }

        [HttpGet]
        public async Task<ActionResult> Schedules(string search = "", int page = 1,
            int? certificationId = null, int? courseId = null, bool includeFilters = false, string examMonth = null)
        {
            var member = (Member)Session[Key.MEMBER];
            var db = DatabaseRepository.GetInstance();
            var open = OpenLocations(member.Id, DateTime.Now);
            var query = db.ExamSchedules.AsNoTracking()
                .Where(x => open.Any(l => l.ExamScheduleId == x.Id));
            var filters = includeFilters ? await query.Select(x => new
            {
                CourseId = x.CourseId,
                Course = x.Course.Name,
                CertificationId = x.Course.CertificationId,
                Certification = x.Course.Certification.Name
            }).Distinct().OrderBy(x => x.Certification).ThenBy(x => x.Course).ToListAsync() : null;
            if (certificationId.HasValue)
                query = query.Where(x => x.Course.CertificationId == certificationId.Value);
            if (courseId.HasValue)
                query = query.Where(x => x.CourseId == courseId.Value);
            if (!String.IsNullOrWhiteSpace(examMonth))
            {
                DateTime monthStart;
                if (!DateTime.TryParseExact(examMonth, "yyyy-MM", System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out monthStart) || monthStart >= new DateTime(9999, 12, 1))
                    return new HttpStatusCodeResult(400);
                var nextMonth = monthStart.AddMonths(1);
                query = query.Where(x => x.ExamDate >= monthStart && x.ExamDate < nextMonth);
            }
            if (!String.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();
                query = query.Where(x => x.Course.Name.Contains(search)
                    || x.Course.Certification.Name.Contains(search)
                    || x.ExamScheduleLocations.Any(l => l.Location.Name.Contains(search)));
            }
            const int pageSize = 20;
            int total = await query.CountAsync();
            page = Math.Max(1, Math.Min(page, Math.Max(1, (total + pageSize - 1) / pageSize)));
            var rows = await query.OrderBy(x => x.ExamDate).ThenBy(x => x.StartTime).ThenBy(x => x.Id)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .Select(x => new
                {
                    x.Id, x.ExamDate, x.StartTime, x.EndTime,
                    Course = x.Course.Name,
                    Certification = x.Course.Certification.Name,
                    CertificationImage = x.Course.Certification.Image,
                    LocationCount = x.ExamScheduleLocations.Count()
                }).ToListAsync();
            var data = rows.Select(x => new
            {
                x.Id, x.Course, x.Certification, x.LocationCount,
                LogoUrl = String.IsNullOrWhiteSpace(x.CertificationImage)
                    ? null : Url.Content("~/Files/" + x.CertificationImage),
                Date = x.ExamDate.ToString("dddd, dd MMMM yyyy", System.Globalization.CultureInfo.GetCultureInfo("id-ID")),
                Time = x.StartTime.ToString(@"hh\:mm") + " \u2013 " + x.EndTime.ToString(@"hh\:mm")
            });
            return Json(new { page, total, pageSize, data, filters }, JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Submit(CreatePostViewModel data)
        {
            if (!ModelState.IsValid || data == null || !data.Agreement || data.Ids == null
                || data.Ids.Count != 1 || !data.Ids.First().Value)
                return ResponseJson("error", "Pilihan pendaftaran tidak valid.");

            int locationId = data.Ids.First().Key;
            var db = DatabaseRepository.GetInstance();
            bool valid = await db.ExamScheduleLocations.AnyAsync(x => x.Id == locationId
                && !x.ExamSchedule.IsBookingClosed && x.ExamSchedule.ExamDate > DateTime.Now
                && x.ExamSchedule.Course.Certification.CertificationMembershipTypes
                    .Any(m => m.MembershipTypeId == data.MembershipType));
            if (!valid)
                return ResponseJson("error", "Jadwal atau jenis kepesertaan tidak tersedia.");

            var member = (Member)Session[Key.MEMBER];
            var registration = new ExamScheduleRegistrationController { ControllerContext = ControllerContext };
            int result = await registration.CreateHandler(data, member, 1, true);
            switch (result)
            {
                case 0:
                    return ResponseJson("successAndRedirect", "Registrasi ujian telah disimpan",
                        Url.Action("Detail", "ExamScheduleRegistration"));
                case 1: return ResponseJson("error", "Jadwal ujian yang dipilih berbenturan.");
                case 2: return ResponseJson("error", "Anda sudah memiliki jadwal dengan subjek yang sama.");
                case 3: return ResponseJson("error", "Pilih satu jadwal untuk setiap subjek.");
                case 4: return ResponseJson("error", "Korektor tidak dapat mendaftar pada jadwal ini.");
                case 5: return ResponseJson("error", "Pengawas tidak dapat mendaftar pada jadwal ini.");
                case 6: return ResponseJson("error", "Anda bukan anggota aktif.");
                case 7: return ResponseJson("error", "Kuota lokasi sudah penuh. Silakan pilih lokasi atau jadwal lain.");
                case 8: return ResponseJson("error", "Pendaftaran untuk jadwal ini sudah ditutup. Silakan pilih jadwal lain.");
                default: return ResponseJson("error", "Pendaftaran belum dapat diproses.");
            }
        }

        [HttpGet]
        public async Task<ActionResult> Options(int id)
        {
            var member = (Member)Session[Key.MEMBER];
            var db = DatabaseRepository.GetInstance();
            var schedule = await db.ExamSchedules.AsNoTracking().Where(x => x.Id == id)
                .Select(x => new { CertificationId = x.Course.CertificationId, Agreement = x.Course.Certification.Agreement })
                .FirstOrDefaultAsync();
            if (schedule == null)
                return HttpNotFound();

            var locations = await OpenLocations(member.Id, DateTime.Now)
                .Where(x => x.ExamScheduleId == id)
                .OrderBy(x => x.Location.Name)
                .Select(x => new
                {
                    x.Id, Name = x.Location.Name, x.Location.Description, x.Location.Quota,
                    Taken = x.ExamScheduleRegistrationDetails.Count(d =>
                        !d.ExamScheduleVerifications.Any() || d.ExamScheduleVerifications
                            .OrderByDescending(v => v.Date).ThenByDescending(v => v.Id)
                            .Select(v => (int?)v.Approved).FirstOrDefault() != -1)
                })
                .ToListAsync();
            if (locations.Count == 0)
                return HttpNotFound();

            var memberships = await db.CertificationMembershipTypes.AsNoTracking()
                .Where(x => x.CertificationId == schedule.CertificationId)
                .Select(x => new { Id = x.MembershipTypeId, Name = x.MembershipType.Name })
                .Distinct().OrderBy(x => x.Name).ToListAsync();
            return Json(new
            {
                certificationId = schedule.CertificationId,
                agreement = HttpUtility.HtmlDecode(schedule.Agreement ?? ""),
                locations = locations.Select(x => new
                {
                    x.Id, x.Name, x.Description,
                    Remaining = x.Quota.HasValue ? (int?)Math.Max(0, x.Quota.Value - x.Taken) : null
                }),
                memberships
            }, JsonRequestBehavior.AllowGet);
        }
    }
}
