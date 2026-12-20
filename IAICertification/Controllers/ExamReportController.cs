// IAICertification, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null
// IAICertification.Controllers.ExamReportController
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Data.Entity;
using System.Threading.Tasks;
using System.Web.Mvc;
using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Controllers;
using IAICertification.Extensions;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.ExamReport;
using IAICertification.WebServices;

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
			Certifications = certificationRepository.Get()
		};
		if (base.Session[Key.REPORT_TRACKING] != null)
		{
			data.ExamSchedules = (List<ExamSchedule>)base.Session[Key.REPORT_TRACKING];
			if (base.Session[Key.REPORT_TRACKING_SEARCH] != null)
			{
				TrackingPostViewModel temp = (TrackingPostViewModel)base.Session[Key.REPORT_TRACKING_SEARCH];
				base.TempData["Certification"] = temp.CertificationId;
				base.TempData["Course"] = temp.CourseId;
				base.TempData["Period"] = temp.PeriodId;
				base.TempData["StartDate"] = (temp.StartDate.HasValue ? temp.StartDate.Value.ToString("dd MMMM yyyy") : "");
				base.TempData["EndDate"] = (temp.EndDate.HasValue ? temp.EndDate.Value.ToString("dd MMMM yyyy") : "");
			}
		}
		return View(data);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Admin")]
	public ActionResult Tracking(TrackingPostViewModel temp)
	{
		base.Session[Key.REPORT_TRACKING] = examScheduleRepository.Get((ExamSchedule x) => ((temp.CertificationId == 0) ? true : (temp.CertificationId == x.Course.CertificationId)) && ((temp.CourseId == 0) ? true : (temp.CourseId == x.CourseId)) && ((temp.PeriodId == 0) ? true : (temp.PeriodId == x.PeriodId)) && ((temp.StartDate == null) ? true : (x.ExamDate >= temp.StartDate)) && ((temp.EndDate == null) ? true : (x.ExamDate <= temp.EndDate))).ToList();
		base.Session[Key.REPORT_TRACKING_SEARCH] = temp;
		return RedirectToAction("Tracking");
	}

	public async Task<ActionResult> Download(int id)
	{
		ExamSchedule examSchedule = examScheduleRepository.Find(id);
		List<ExamScheduleRegistrationDetail> detail = examSchedule.ExamScheduleLocations.SelectMany((ExamScheduleLocation x) => x.ExamScheduleRegistrationDetails).ToList();
		var temp = detail.Select(async delegate (ExamScheduleRegistrationDetail x)
		{
			string name = x.ExamScheduleLocation.ExamSchedule.Course.Certification.Name;
			string tanggal_Ujian = x.ExamScheduleLocation.ExamSchedule.ExamDate.ToString("dd MMMM yyyy");
			string waktu_Ujian = x.ExamScheduleLocation.ExamSchedule.StartTime.ToTime() + " - " + x.ExamScheduleLocation.ExamSchedule.EndTime.ToTime();
			string name2 = x.ExamScheduleLocation.ExamSchedule.Course.Name;
			IEnumerable<WebServiceRegion> source = (await regionWebService.GetRegion(base.Request)).Where((WebServiceRegion y) => y.Id == x.ExamScheduleLocation.Location.RegionId);
			string name3 = source.FirstOrDefault().Name;
			string name4 = x.ExamScheduleLocation.Location.Name;
			var berita_Acara = x.ExamScheduleLocation.ExamScheduleLocationInvigilators.Select((ExamScheduleLocationInvigilator y) => new
			{
				Nama = ((y.ExamReport == null) ? "" : y.ExamReport.User.Username),
				Deskripsi = ((y.ExamReport == null) ? "" : y.ExamReport.Description)
			}).ToList();
			string memberId = x.ExamScheduleRegistration.MemberId;
			string memberId2 = (await memberWebService.GetMember(base.Request, x.ExamScheduleRegistration.MemberId)).MemberId;
			string name5 = (await memberWebService.GetMember(base.Request, x.ExamScheduleRegistration.MemberId)).Name;
			return new
			{
				Sertifikasi = name,
				Tanggal_Ujian = tanggal_Ujian,
				Waktu_Ujian = waktu_Ujian,
				Subjek_Ujian = name2,
				Wilayah = name3,
				Lokasi_Ujian = name4,
				Berita_Acara = berita_Acara,
				EmailIAI = memberId,
				No_Anggota = memberId2,
				Nama = name5,
				Status = ((x.ExamLogs != null && x.ExamLogs.Count() > 0) ? "Hadir" : "Tidak Hadir")
			};
		}).ToList();
		List<object> temps = new List<object>();
		foreach (var item in temp)
		{
			List<object> list = temps;
			list.Add(await item);
		}
		return ResponseJson("success", JsonSerialize(temps));
	}

	[AuthorizeUser(Type = "Admin")]
	private List<ExamScheduleLocationInvigilator> GetInvigilatorByUserId(int? id)
	{
		if (id.HasValue)
		{
			return examScheduleRepository.GetInvigilators((ExamScheduleLocationInvigilator x) => x.UserId == ((int?)id).Value);
		}
		return examScheduleRepository.GetInvigilators((ExamScheduleLocationInvigilator x) => true);
	}

	[AuthorizeUser(Type = "Tutor")]
	public ActionResult Index()
	{
		User tutor = (User)Session[Key.TUTOR];
		var assignedLocations = DatabaseRepository.GetInstance().ExamScheduleLocationInvigilators.AsNoTracking()
			.Where(x => x.UserId == tutor.Id)
			.Select(x => new
			{
				CertificationId = x.ExamScheduleLocation.ExamSchedule.Course.Certification.Id,
				CertificationName = x.ExamScheduleLocation.ExamSchedule.Course.Certification.Name,
				CourseId = x.ExamScheduleLocation.ExamSchedule.Course.Id,
				CourseName = x.ExamScheduleLocation.ExamSchedule.Course.Name,
				LocationId = x.ExamScheduleLocation.Location.Id,
				LocationName = x.ExamScheduleLocation.Location.Name
			})
			.ToList();

		return View(new IndexViewModel
		{
			Invigilators = new List<ExamScheduleLocationInvigilator>(),
			Certifications = assignedLocations
				.GroupBy(x => new { x.CertificationId, x.CertificationName })
				.Select(x => new ExamReportFilterOption { Id = x.Key.CertificationId, Name = x.Key.CertificationName })
				.OrderBy(x => x.Name).ToList(),
			Courses = assignedLocations
				.GroupBy(x => new { x.CourseId, x.CourseName })
				.Select(x => new ExamReportFilterOption { Id = x.Key.CourseId, Name = x.Key.CourseName })
				.OrderBy(x => x.Name).ToList(),
			Locations = assignedLocations
				.GroupBy(x => new { x.LocationId, x.LocationName })
				.Select(x => new ExamReportFilterOption { Id = x.Key.LocationId, Name = x.Key.LocationName })
				.OrderBy(x => x.Name).ToList()
		});
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Tutor")]
	public ActionResult Data(int draw = 1, int start = 0, int length = 10, int certificationId = 0, int courseId = 0, int locationId = 0, string examDate = null)
	{
		User user = (User)Session[Key.TUTOR];
		var db = DatabaseRepository.GetInstance();
		var query = db.ExamScheduleLocationInvigilators.AsNoTracking().Where(x => x.UserId == user.Id);
		int recordsTotal = query.Count();
		query = query
			.Where(x => certificationId <= 0 || x.ExamScheduleLocation.ExamSchedule.Course.CertificationId == certificationId)
			.Where(x => courseId <= 0 || x.ExamScheduleLocation.ExamSchedule.CourseId == courseId)
			.Where(x => locationId <= 0 || x.ExamScheduleLocation.LocationId == locationId);

		if (!string.IsNullOrWhiteSpace(examDate))
		{
			DateTime selectedDate;
			if (!DateTime.TryParseExact(examDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out selectedDate))
				return new HttpStatusCodeResult(400, "Format tanggal ujian tidak valid.");

			DateTime dateStart = selectedDate.Date;
			DateTime dateEnd = dateStart.AddDays(1);
			query = query.Where(x => x.ExamScheduleLocation.ExamSchedule.ExamDate >= dateStart
				&& x.ExamScheduleLocation.ExamSchedule.ExamDate < dateEnd);
		}

		string search = (Request.Form["search[value]"] ?? string.Empty).Trim();
		if (!string.IsNullOrEmpty(search))
			query = query.Where(x => x.ExamScheduleLocation.ExamSchedule.Course.Certification.Name.Contains(search) ||
				x.ExamScheduleLocation.ExamSchedule.Course.Name.Contains(search) ||
				x.ExamScheduleLocation.Location.Name.Contains(search) ||
				(x.ExamReport != null && x.ExamReport.Description.Contains(search)));

		int recordsFiltered = query.Count();
		var projected = query.Select(x => new
		{
			LocationId = x.ExamScheduleLocationId,
			Certification = x.ExamScheduleLocation.ExamSchedule.Course.Certification.Name,
			Course = x.ExamScheduleLocation.ExamSchedule.Course.Name,
			ExamDate = x.ExamScheduleLocation.ExamSchedule.ExamDate,
			StartTime = x.ExamScheduleLocation.ExamSchedule.StartTime,
			EndTime = x.ExamScheduleLocation.ExamSchedule.EndTime,
			Location = x.ExamScheduleLocation.Location.Name,
			Report = x.ExamReport == null ? null : x.ExamReport.Description,
			Attended = x.ExamScheduleLocation.ExamScheduleRegistrationDetails.Count(rd => rd.ExamLogs.Any()),
			Absent = x.ExamScheduleLocation.ExamScheduleRegistrationDetails.Count(rd => !rd.ExamLogs.Any())
		});

		bool descending = string.Equals(Request.Form["order[0][dir]"], "desc", StringComparison.OrdinalIgnoreCase);
		switch (Request.Form["order[0][column]"])
		{
			case "0": projected = descending ? projected.OrderByDescending(x => x.Certification) : projected.OrderBy(x => x.Certification); break;
			case "1": projected = descending ? projected.OrderByDescending(x => x.Course) : projected.OrderBy(x => x.Course); break;
			case "2": projected = descending ? projected.OrderByDescending(x => x.ExamDate) : projected.OrderBy(x => x.ExamDate); break;
			case "4": projected = descending ? projected.OrderByDescending(x => x.Location) : projected.OrderBy(x => x.Location); break;
			case "5": projected = descending ? projected.OrderByDescending(x => x.Attended) : projected.OrderBy(x => x.Attended); break;
			case "6": projected = descending ? projected.OrderByDescending(x => x.Absent) : projected.OrderBy(x => x.Absent); break;
			case "7": projected = descending ? projected.OrderByDescending(x => x.Report) : projected.OrderBy(x => x.Report); break;
			default: projected = projected.OrderByDescending(x => x.ExamDate).ThenByDescending(x => x.StartTime).ThenBy(x => x.LocationId); break;
		}

		start = Math.Max(0, start);
		length = Math.Max(1, Math.Min(100, length));
		DateTime now = DateTime.Now;
		var rows = projected.Skip(start).Take(length).ToList().Select(x =>
		{
			bool finished = x.ExamDate.Date.Add(x.EndTime) <= now;
			return new
			{
				certification = x.Certification,
				course = x.Course,
				examDate = x.ExamDate.ToString("dd MMMM yyyy"),
				time = x.StartTime.ToTime() + " - " + x.EndTime.ToTime(),
				location = x.Location,
				attended = finished ? x.Attended.ToString() : "-",
				absent = finished ? x.Absent.ToString() : "-",
				report = string.IsNullOrWhiteSpace(x.Report) ? "-" : x.Report,
				status = string.IsNullOrWhiteSpace(x.Report) ? "Belum Selesai" : "Selesai",
				download = "<button type=\"button\" data-location-id=\"" + x.LocationId + "\" class=\"btn btn-default btn-report\">Download</button>",
				detailUrl = Url.Action("DetailLocation", "ExamSchedule", new { l = x.LocationId })
			};
		});
		return Json(new { draw, recordsTotal, recordsFiltered, data = rows });
	}

	[AuthorizeUser(Type = "Tutor")]
	public ActionResult Create(int? id)
	{
		User user = (User)base.Session[Key.TUTOR];
		List<ExamScheduleLocationInvigilator> examLocations = (from esl in GetInvigilatorByUserId(user.Id)
															   where esl.ExamReport == null && esl.ExamScheduleLocation.ExamSchedule.ExamDate.AddMinutes(esl.ExamScheduleLocation.ExamSchedule.EndTime.TotalMinutes) <= DateTime.Now && esl.ExamScheduleLocation.ExamSchedule.ExamDate.Date == DateTime.Now.Date
															   select esl).ToList();
		CreateViewModel data = new CreateViewModel();
		if (examLocations.Count == 0)
		{
			return View(data);
		}
		data = new CreateViewModel
		{
			certifications = examLocations.Select((ExamScheduleLocationInvigilator x) => x.ExamScheduleLocation.ExamSchedule.Course.Certification).ToList(),
			Invigilators = examLocations
		};
		return View(data);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Tutor")]
	public ActionResult Create(ExamReport data)
	{
		User user = (User)base.Session[Key.TUTOR];
		data.Details = "";
		data.UserId = user.Id;
		examReportRepository.Add(data);
		return ResponseJson("successAndRedirect", "Berita acara ujian berhasil disimpan", base.Url.Action("Index"));
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Tutor")]
	public async Task<ActionResult> GetDetail(int examLocationId)
	{
		ExamScheduleLocation location = examScheduleRepository.GetLocations((ExamScheduleLocation x) => x.Id == examLocationId).FirstOrDefault();
		List<string> memberIds = location.ExamScheduleRegistrationDetails.Select((ExamScheduleRegistrationDetail rd) => rd.ExamScheduleRegistration.MemberId).Distinct().ToList();
		List<Member> members = new List<Member>();
		List<string> ids = memberIds.Distinct().ToList();
		if (ids.Count > 0)
		{
			List<Member> memberList = new List<Member>();
			foreach (string id in ids.ToList())
			{
				List<Member> list = memberList;
				list.Add(await memberWebService.GetMember(base.Request, id));
			}
			members = memberList;
		}
		var tempDetails = location.ExamScheduleRegistrationDetails.Select(async delegate (ExamScheduleRegistrationDetail x)
		{
			string memberId = (await memberWebService.GetMember(base.Request, x.ExamScheduleRegistration.MemberId)).MemberId;
			return new
			{
				MemberId = memberId,
				ExamScheduleRegistrationId = x.ExamScheduleRegistrationId,
				EmailIAI = x.ExamScheduleRegistration.MemberId,
				MembershipType = x.ExamScheduleRegistration.MembershipType.Name,
				Status = ((x.ExamLogs.Count() > 0) ? "Hadir" : "Tidak Hadir")
			};
		}).ToList();
		List<object> details = new List<object>();
		List<object> list2;
		foreach (var item in tempDetails)
		{
			list2 = details;
			list2.Add(await item);
		}
		string name = location.ExamSchedule.Course.Certification.Name;
		string name2 = location.ExamSchedule.Course.Name;
		var examSchedule = new
		{
			ExamDate = location.GetStartDateTime().ToString("dd MMMM yyyy"),
			StartTime = location.GetStartDateTime().TimeOfDay.ToTime(),
			EndTime = location.GetEndDateTime().TimeOfDay.ToTime()
		};
		string name3 = location.Location.Name;
		list2 = details;
		Dictionary<string, Member> members2 = members.ToDictionary((Member m) => m.Id, (Member m) => m);
		IEnumerable<WebServiceRegion> source = (await regionWebService.GetRegion(base.Request)).Where((WebServiceRegion x) => x.Id == location.Location.RegionId);
		string name4 = source.FirstOrDefault().Name;
		var temp = new
		{
			Certification = name,
			Course = name2,
			ExamSchedule = examSchedule,
			Location = name3,
			ExamScheduleRegistrationDetails = list2,
			members = members2,
			Region = name4
		};
		string data = JsonSerialize(temp);
		return ResponseJson("success", data);
	}
}
