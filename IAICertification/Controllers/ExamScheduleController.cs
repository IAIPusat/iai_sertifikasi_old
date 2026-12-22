using System;
using System.Collections.Generic;
using System.Linq;
using System.Data.Entity;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Web.Mvc;
using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Extensions;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.ExamSchedule;

namespace IAICertification.Controllers
{

	public class ExamScheduleController : BaseController
	{
		private ExamScheduleRepository examScheduleRepository;

		private CertificationRepository certificationRepository;

		private PeriodRepository periodRepository;

		private CourseRepository courseRepository;

		private UserRepository userRepository;

		private CaseRepository caseRepository;

		private ExamCaseRepository examCaseRepository;

		private CaseSettingRepository caseSettingRepository;

		private NotificationRepository notificationRepository;

		private EmailRepository emailRepository;

		private RegionRepository regionRepository;

		private SyllabusRepository syllabusRepository;

		private TimeExtensionRepository timeExtensionRepository;

		private CaseTypeRepository caseTypeRepository;

		private ExamLogRepository examLogRepository;

		private ExamCorrectorRepository examCorrectorRepository;

		private ExamScheduleRegistrationRepository examScheduleRegistrationRepository;

		private LoginExamRepository loginExamRepository;

		public ExamScheduleController()
		{
			examScheduleRepository = ExamScheduleRepository.GetInstance();
			certificationRepository = CertificationRepository.GetInstance();
			periodRepository = PeriodRepository.GetInstance();
			courseRepository = CourseRepository.GetInstance();
			userRepository = UserRepository.GetInstance();
			caseRepository = CaseRepository.GetInstance();
			examCaseRepository = ExamCaseRepository.GetInstance();
			caseSettingRepository = CaseSettingRepository.GetInstance();
			notificationRepository = NotificationRepository.GetInstance();
			emailRepository = EmailRepository.GetInstance();
			regionRepository = RegionRepository.GetInstance();
			syllabusRepository = SyllabusRepository.GetInstance();
			timeExtensionRepository = TimeExtensionRepository.GetInstance();
			caseTypeRepository = CaseTypeRepository.GetInstance();
			examLogRepository = ExamLogRepository.GetInstance();
			examCorrectorRepository = ExamCorrectorRepository.GetInstance();
			examScheduleRegistrationRepository = ExamScheduleRegistrationRepository.GetInstance();
			loginExamRepository = LoginExamRepository.GetInstance();
		}

		[AuthorizeUser(Type = "Admin")]
		public User CurrAdmin()
		{
			return (User)base.Session[Key.ADMIN];
		}

		[AuthorizeUser(Type = "Tutor")]
		public User CurrUser()
		{
			return (User)base.Session[Key.TUTOR];
		}

		[AuthorizeUser(Type = "Admin")]
		public ActionResult Index()
		{
			IndexViewModel model = new IndexViewModel { Certifications = certificationRepository.Get() };
			return View(model);
		}

		[HttpPost]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult Data(int? certificationId, DateTime? examDate)
		{
			int draw = ParseRequestInt("draw", 1);
			int start = Math.Max(0, ParseRequestInt("start", 0));
			int length = Math.Max(1, Math.Min(100, ParseRequestInt("length", 10)));
			string search = Request.Form["search[value]"];
			string sortColumn = Request.Form["order[0][column]"];
			string sortDirection = Request.Form["order[0][dir]"];

			var query = DatabaseRepository.GetInstance().ExamSchedules.AsNoTracking().AsQueryable();
			int recordsTotal = query.Count();
			if (certificationId.HasValue)
				query = query.Where(x => x.Course.CertificationId == certificationId.Value);
			if (examDate.HasValue)
			{
				DateTime date = examDate.Value.Date;
				DateTime nextDate = date.AddDays(1);
				query = query.Where(x => x.ExamDate >= date && x.ExamDate < nextDate);
			}
			if (!String.IsNullOrWhiteSpace(search))
				query = query.Where(x => x.Course.Certification.Name.Contains(search) || x.Course.Name.Contains(search) || x.Period.Name.Contains(search));

			int recordsFiltered = query.Count();
			bool descending = String.Equals(sortDirection, "desc", StringComparison.OrdinalIgnoreCase);
			switch (sortColumn)
			{
				case "1": query = descending ? query.OrderByDescending(x => x.Course.Certification.Name) : query.OrderBy(x => x.Course.Certification.Name); break;
				case "2": query = descending ? query.OrderByDescending(x => x.Period.Name) : query.OrderBy(x => x.Period.Name); break;
				case "3": query = descending ? query.OrderByDescending(x => x.Course.Name) : query.OrderBy(x => x.Course.Name); break;
				case "4": query = descending ? query.OrderByDescending(x => x.ExamDate) : query.OrderBy(x => x.ExamDate); break;
			default: query = descending ? query.OrderByDescending(x => x.Id) : query.OrderByDescending(x => x.ExamDate).ThenBy(x => x.StartTime); break;
			}

			var rows = query.Skip(start).Take(length).Select(x => new
			{
				id = x.Id,
				certification = x.Course.Certification.Name,
				period = x.Period.Name,
				course = x.Course.Name,
				examDate = x.ExamDate,
				startTime = x.StartTime,
				endTime = x.EndTime
			}).ToList();
			var synchronizableIds = new IndexViewModel().GetNeedSynchronizeIds(rows.Select(x => x.id).ToList());
			var data = rows.Select(x => new
			{
				x.id,
				x.certification,
				x.period,
				x.course,
				examDate = x.examDate.ToString("dd MMMM yyyy"),
				time = x.startTime.ToString(@"hh\:mm") + " - " + x.endTime.ToString(@"hh\:mm"),
				canSynchronize = x.examDate.Date.Add(x.startTime) > DateTime.Now && synchronizableIds.Contains(x.id),
				detailUrl = Url.Action("Detail", "ExamSchedule", new { id = x.id })
			});
			return Json(new { draw, recordsTotal, recordsFiltered, data });
		}

		private int ParseRequestInt(string key, int defaultValue)
		{
			int value;
			return Int32.TryParse(Request.Form[key], out value) ? value : defaultValue;
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult Index(IndexViewModel data)
		{
			if (base.ModelState.IsValid && data.Ids.Where((KeyValuePair<int, bool> t) => t.Value).Count() > 0)
			{
				base.Session[Key.EXAM_SCHEDULE_IDS] = data.Ids.Where((KeyValuePair<int, bool> t) => t.Value).ToDictionary((KeyValuePair<int, bool> t) => t.Key, (KeyValuePair<int, bool> t) => t.Value);
				return ResponseJson("redirect", base.Url.Action("Edit"));
			}
			return ResponseJson("redirect", base.Url.Action("Index"));
		}

		[AuthorizeUser(Type = "Admin")]
		public async Task<ActionResult> Create()
		{
			CreateViewModel createViewModel = new CreateViewModel
			{
				Certifications = certificationRepository.Get(),
				Periods = periodRepository.Get(),
				Courses = courseRepository.Get()
			};
			CreateViewModel createViewModel2 = createViewModel;
			createViewModel2.Locations = await regionRepository.GetDictionary(base.Request);
			createViewModel.Correctors = userRepository.GetCorrector();
			createViewModel.Invigilators = userRepository.GetInvigilator();
			return View(createViewModel);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult Create(ExamSchedule data)
		{
			data.Users = data.Users ?? new List<User>();
			Period period = periodRepository.Find(data.PeriodId);
			if (period == null || data.ExamDate > period.EndDate || data.ExamDate < period.StartDate)
			{
				return ResponseJson("error", "Tanggal ujian harus berada dalam periode yang dipilih");
			}
			Course course = courseRepository.Find(data.CourseId);
			if (course == null || data.Users.Count() < course.CourseHistories.Where((CourseHistory x) => !x.ValidTo.HasValue).LastOrDefault().CorrectorCount)
			{
				return ResponseJson("error", "Jumlah korektor tidak mencukupi untuk subjek ujian yang dipilih");
			}
			foreach (ExamScheduleLocation examScheduleLocation in data.ExamScheduleLocations)
			{
				foreach (ExamScheduleLocationInvigilator it in examScheduleLocation.ExamScheduleLocationInvigilators)
				{
					if (examScheduleRepository.GetInvigilators((ExamScheduleLocationInvigilator x) => x.ExamScheduleLocation.ExamSchedule.ExamDate == data.ExamDate && ((x.ExamScheduleLocation.ExamSchedule.StartTime <= data.StartTime && x.ExamScheduleLocation.ExamSchedule.EndTime >= data.StartTime) || (x.ExamScheduleLocation.ExamSchedule.StartTime <= data.EndTime && x.ExamScheduleLocation.ExamSchedule.EndTime >= data.EndTime)) && x.UserId == it.UserId).Count() > 0)
					{
						return ResponseJson("error", "Pengawas " + userRepository.Find(data.UserId).Username + " sudah ditugaskan untuk mengawas pada tanggal dan waktu yang sama");
					}
				}
			}
			data.Date = DateTime.Now;
			data.UserId = CurrAdmin().Id;
			List<User> list = new List<User>();
			foreach (User user in data.Users)
			{
				list.Add(userRepository.Find(user.Id));
			}
			data.Users = list;
			examScheduleRepository.Add(data);
			Email emailTemplate = emailRepository.Find(1012);
			if (emailTemplate == null)
			{
				return ResponseJson("warningAndRedirect", "Jadwal ujian tersimpan, tetapi template email pemberitahuan tidak ditemukan.", base.Url.Action("Index"));
			}
			Email email = emailTemplate.Clone();
			bool notificationFailed = false;
			string content = email.Content;
			string content2 = email.Content;
			ExamScheduleLocation item;
			foreach (ExamScheduleLocation item2 in data.ExamScheduleLocations.ToList())
			{
				item = item2;
				foreach (ExamScheduleLocationInvigilator item3 in item.ExamScheduleLocationInvigilators.ToList())
				{
					content2 = content;
					Course course2 = courseRepository.Find(data.CourseId);
					string newValue = regionRepository.GetLocations((Location x) => x.Id == item.LocationId).FirstOrDefault().Name.ToLower();
					content2 = content2.Replace("{SERTIFIKASI}", course2.Certification.Name.ToLower());
					content2 = content2.Replace("{SUBJEKUJIAN}", course2.Name.ToLower());
					content2 = content2.Replace("{TANGGALUJIAN}", item.ExamSchedule.ExamDate.ToString("dd MMMM yyyy"));
					content2 = content2.Replace("{WAKTUMULAI}", item.ExamSchedule.StartTime.ToTime());
					content2 = content2.Replace("{WAKTUSELESAI}", item.ExamSchedule.EndTime.ToTime());
					content2 = content2.Replace("{LOKASI}", newValue);
					Notification entity = new Notification
					{
						From = CurrAdmin().Id.ToString(),
						To = item3.UserId.ToString(),
						Subject = "Jadwal Mengawas Ujian",
						SendOn = DateTime.Now,
						Content = content2
					};
					notificationRepository.Add(entity);
					email.Content = content2;
					item3.User = userRepository.Find(item3.UserId);
					try
					{
						SendEmail(item3.User.EmailIAI, email);
						SendEmail(item3.User.Email, email);
					}
					catch (Exception exception)
					{
						notificationFailed = true;
						Debug.WriteLine("Email pemberitahuan jadwal gagal dikirim: " + exception);
					}
				}
			}
			string message = notificationFailed
				? "Jadwal ujian tersimpan, tetapi sebagian email pemberitahuan gagal dikirim."
				: "Jadwal ujian telah disimpan";
			return ResponseJson(notificationFailed ? "warningAndRedirect" : "successAndRedirect", message, base.Url.Action("Index"));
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
		public async Task<ActionResult> Edit()
		{
			if (base.Session[Key.EXAM_SCHEDULE_IDS] != null)
			{
				Dictionary<int, bool> ids = (Dictionary<int, bool>)base.Session[Key.EXAM_SCHEDULE_IDS];
				EditViewModel editViewModel = new EditViewModel
				{
					Certifications = certificationRepository.Get(),
					Periods = periodRepository.Get(),
					Courses = courseRepository.Get()
				};
				EditViewModel editViewModel2 = editViewModel;
				editViewModel2.Locations = await regionRepository.GetDictionary(base.Request);
				editViewModel.Correctors = userRepository.GetCorrector();
				editViewModel.Invigilators = userRepository.GetInvigilator();
				editViewModel.ExamSchedules = examScheduleRepository.Get(ids.Select((KeyValuePair<int, bool> x) => x.Key).ToList());
				return View(editViewModel);
			}
			return RedirectToAction("Index");
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult Edit(ExamSchedule data)
		{
			data.Users = data.Users ?? new List<User>();
			Period period = periodRepository.Find(data.PeriodId);
			if (period == null || data.ExamDate > period.EndDate || data.ExamDate < period.StartDate)
			{
				return ResponseJson("error", "Tanggal ujian harus berada dalam periode yang dipilih");
			}
			ExamCorrector examCorrector = examCorrectorRepository.Get((ExamCorrector x) => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == data.Id).LastOrDefault();
			Course course = courseRepository.Find(data.CourseId);
			if (course == null || data.Users.Count() < (from x in course.CourseHistories
														where (examCorrector != null && x.ValidTo.HasValue && examCorrector.GeneratedAt < x.ValidTo) || !x.ValidTo.HasValue
														orderby x.Id
														select x).FirstOrDefault().CorrectorCount)
			{
				return ResponseJson("error", "Jumlah korektor tidak mencukupi untuk subjek ujian yang dipilih");
			}
			ExamSchedule examSchedule = examScheduleRepository.Find(data.Id);
			examSchedule.CourseId = data.CourseId;
			examSchedule.ExamDate = data.ExamDate;
			examSchedule.EndTime = data.EndTime;
			examSchedule.PeriodId = data.PeriodId;
			examSchedule.StartTime = data.StartTime;
			examSchedule.UserId = CurrAdmin().Id;
			foreach (ExamScheduleLocation item4 in data.ExamScheduleLocations.ToList())
			{
				ExamScheduleLocation examScheduleLocation;
				if (examSchedule.ExamScheduleLocations.Where((ExamScheduleLocation x) => x.LocationId == item4.LocationId).Count() <= 0)
				{
					examScheduleLocation = item4;
					examSchedule.ExamScheduleLocations.Add(examScheduleLocation);
				}
				else
				{
					examScheduleLocation = examSchedule.ExamScheduleLocations.Where((ExamScheduleLocation x) => x.Location.Id == item4.LocationId).FirstOrDefault();
					examScheduleLocation.IsIpAddressActive = item4.IsIpAddressActive;
				}
				foreach (ExamScheduleLocationInvigilator item6 in item4.ExamScheduleLocationInvigilators.ToList())
				{
					if (examScheduleLocation.ExamScheduleLocationInvigilators.Where((ExamScheduleLocationInvigilator x) => x.UserId == item6.UserId).Count() <= 0)
					{
						examScheduleLocation.ExamScheduleLocationInvigilators.Add(item6);
					}
				}
				foreach (ExamScheduleLocationInvigilator item5 in examScheduleLocation.ExamScheduleLocationInvigilators.ToList())
				{
					if (item4.ExamScheduleLocationInvigilators.Where((ExamScheduleLocationInvigilator x) => x.UserId == item5.UserId).Count() <= 0)
					{
						examScheduleLocation.ExamScheduleLocationInvigilators.Remove(item5);
					}
				}
			}
			foreach (ExamScheduleLocation item3 in examSchedule.ExamScheduleLocations.ToList())
			{
				if (data.ExamScheduleLocations.Where((ExamScheduleLocation x) => x.LocationId == item3.LocationId).Count() > 0)
				{
					continue;
				}
				foreach (ExamScheduleLocationInvigilator item7 in item3.ExamScheduleLocationInvigilators.ToList())
				{
					item3.ExamScheduleLocationInvigilators.Remove(item7);
				}
				examScheduleRepository.RemoveLocation(item3);
			}
			foreach (User item2 in data.Users.ToList())
			{
				if (examSchedule.Users.Where((User x) => x.Id == item2.Id).Count() <= 0)
				{
					examSchedule.Users.Add(userRepository.Find(item2.Id));
				}
			}
			foreach (User item in examSchedule.Users.ToList())
			{
				if (data.Users.Where((User x) => x.Id == item.Id).Count() <= 0)
				{
					examSchedule.Users.Remove(item);
				}
			}
			examScheduleRepository.Update(examSchedule);
			return ResponseJson("successAndRedirect", "Jadwal ujian telah diubah", base.Url.Action("Index"));
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public async Task<ActionResult> SetBookingStatus(int id, bool isBookingClosed)
		{
			var db = DatabaseRepository.GetInstance();
			var schedule = await db.ExamSchedules.FindAsync(id);
			if (schedule == null)
				return HttpNotFound();
			schedule.IsBookingClosed = isBookingClosed;
			await db.SaveChangesAsync();
			return RedirectToAction("Detail", new { id });
		}

		[AuthorizeUser(Type = "Admin")]
		public ActionResult Detail(int id)
		{
			ExamSchedule examSchedule = examScheduleRepository.Find(id);
			DetailViewModel data = new DetailViewModel
			{
				ExamSchedule = examSchedule,
				Request = base.Request
			};
			var db = DatabaseRepository.GetInstance();
			var memberEmails = (from detail in db.ExamScheduleRegistrationDetails.AsNoTracking()
						   where detail.ExamScheduleLocation.ExamScheduleId == id
						   where detail.ExamScheduleVerifications.OrderByDescending(x => x.Date)
							.Select(x => (int?)x.Approved).FirstOrDefault() == 1
						   select detail.ExamScheduleRegistration.MemberId).Distinct().ToList();
			var members = new List<MemberDirectoryEntry>();
			const int emailBatchSize = 1000;
			for (int offset = 0; offset < memberEmails.Count; offset += emailBatchSize)
			{
				var batch = memberEmails.Skip(offset).Take(emailBatchSize).ToList();
				var parameters = batch.Select((email, index) => new SqlParameter("@email" + index, email)).ToArray();
				string parameterNames = String.Join(",", parameters.Select(x => x.ParameterName));
				string sql = "SELECT EmailIAI AS Id, EmailIAI, NomorAnggota AS MemberId, NamaLengkap AS Name " +
					"FROM [iai_membership].[dbo].[trAnggota] WHERE EmailIAI IN (" + parameterNames + ")";
				members.AddRange(db.Database.SqlQuery<MemberDirectoryEntry>(sql, parameters).ToList());
			}
			data.Members = members;
			return View(data);
		}

		[AuthorizeUser(Type = "Tutor")]
		public async Task<ActionResult> DetailLocation(int l)
		{
			ExamScheduleLocation examScheduleLocation = examScheduleRepository.GetLocations((ExamScheduleLocation x) => x.Id == l).FirstOrDefault();
			if (examScheduleLocation == null)
				return HttpNotFound();
			DetailLocationViewModel data = new DetailLocationViewModel
			{
				ExamScheduleLocation = examScheduleLocation,
				Request = base.Request
			};
			var emails = await DatabaseRepository.GetInstance().ExamScheduleRegistrationDetails.AsNoTracking()
				.Where(x => x.ExamScheduleLocationId == l && x.ExamScheduleVerifications.OrderByDescending(v => v.Date).ThenByDescending(v => v.Id)
					.Select(v => (int?)v.Approved).FirstOrDefault() == 1)
				.Select(x => x.ExamScheduleRegistration.MemberId).Distinct().ToListAsync();
			data.Members = await new MembershipDirectoryRepository().GetByEmailsAsync(emails);
			return View(data);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult DetailAdmin(int[] Id, int ExtendTime, string type = "a")
		{
			return DetailAdminTutor(Id, ExtendTime, type);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Tutor")]
		public ActionResult DetailTutor(int[] Id, int ExtendTime, string type = "a")
		{
			return DetailAdminTutor(Id, ExtendTime, type);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin|Tutor")]
		public ActionResult DetailAdminTutor(int[] Id, int ExtendTime, string type = "a")
		{
			foreach (int item in Id)
			{
				List<TimeExtension> source = timeExtensionRepository.Get((TimeExtension x) => x.ExamScheduleRegistrationDetailId == item);
				if (source.Count() <= 0)
				{
					TimeExtension timeExtension = new TimeExtension();
					timeExtension.ExamScheduleRegistrationDetailId = item;
					timeExtension.ExtendTime = ExtendTime;
					timeExtensionRepository.Add(timeExtension);
				}
				else
				{
					TimeExtension timeExtension2 = source.FirstOrDefault();
					timeExtension2.ExtendTime = ExtendTime;
					timeExtensionRepository.Update(timeExtension2);
				}
			}
			int firstId = Id[0];
			if (type == "a")
			{
				int id = examScheduleRepository.Get((ExamSchedule x) => (from y in x.ExamScheduleLocations.SelectMany((ExamScheduleLocation y) => y.ExamScheduleRegistrationDetails)
																		 where y.Id == firstId
																		 select y).Count() > 0).FirstOrDefault().Id;
				return ResponseJson("successAndRedirect", "Waktu ujian telah berhasil ditambahkan", base.Url.Action("Detail") + "?id=" + id);
			}
			int id2 = examScheduleRepository.GetLocations((ExamScheduleLocation x) => x.ExamScheduleRegistrationDetails.Where((ExamScheduleRegistrationDetail y) => y.Id == firstId).Count() > 0).FirstOrDefault().Id;
			return ResponseJson("successAndRedirect", "Waktu ujian telah berhasil ditambahkan", base.Url.Action("DetailLocation") + "?l=" + id2);
		}

		[AuthorizeUser(Type = "Admin")]
		public ActionResult Delete(IndexViewModel data)
		{
			if (base.ModelState.IsValid && data.Ids.Where((KeyValuePair<int, bool> t) => t.Value).Count() > 0)
			{
				Dictionary<int, bool> source = data.Ids.Where((KeyValuePair<int, bool> t) => t.Value).ToDictionary((KeyValuePair<int, bool> t) => t.Key, (KeyValuePair<int, bool> t) => t.Value);
				foreach (ExamSchedule item in examScheduleRepository.Get(source.Select((KeyValuePair<int, bool> x) => x.Key).ToList()).ToList())
				{
					foreach (ExamScheduleLocation item2 in item.ExamScheduleLocations.ToList())
					{
						item2.ExamScheduleLocationInvigilators.Clear();
						examScheduleRepository.RemoveLocation(item2);
					}
					item.Users.Clear();
					examScheduleRepository.Delete(item);
				}
			}
			return ResponseJson("successAndRedirect", "Jadwal ujian telah dihapus", base.Url.Action("Index"));
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult Synchronize(int id)
		{
			DateTime today = DateTime.Now.Date;
			List<ExamSchedule> list = examScheduleRepository.Get((ExamSchedule x) => x.Id == id && x.ExamDate >= today).ToList();
			if (list.Count() == 0)
			{
				return ResponseJson("error", "Jadwal ujian sudah lewat");
			}
			ExamSchedule examSchedule = list.FirstOrDefault();
			int courseId = examSchedule.CourseId;
			CaseSetting caseSetting = caseSettingRepository.Get((CaseSetting x) => x.CourseId == courseId && x.ValidTo == null).FirstOrDefault();
			if (caseSetting == null)
			{
				return ResponseJson("error", "Soal belum diatur");
			}
			int num = GenerateExamCaseNew(caseSetting, list);
			if (num < 0)
			{
				return ResponseJson("error", "Soal tidak mencukupi");
			}
			return ResponseJson("success", "Soal telah berhasil digenerate");
		}

		[AuthorizeUser(Type = "Admin")]
		public ActionResult GetCorrector(int Id = -1)
		{
			List<CaseType> list = (from x in caseSettingRepository.GetCaseSettingDetails((CaseSettingDetail x) => x.CaseSetting.CourseId == Id && x.CaseSetting.ValidTo == null)
								   select x.CaseType into x
								   where x.Name.ToLower() != "pilihan ganda"
								   select x).ToList();
			if (list.Count() <= 0)
			{
				return ResponseJson("success", JsonSerialize(new List<User>()));
			}
			Course c = courseRepository.Find(Id) ?? new Course
			{
				CertificationId = -1
			};
			List<User> source = userRepository.Get((User t) => t.UserTypeDetails.Where((UserTypeDetail y) => y.UserType.Name == "Korektor" && y.CaseRole.Name.ToLower() == "soal ujian" && y.CaseType.Name.ToLower() != "pilihan ganda" && y.CertificationId == c.CertificationId).Count() > 0).ToList();
			foreach (CaseType item in list)
			{
				source = source.Where((User x) => x.UserTypeDetails.Where((UserTypeDetail y) => y.UserType.Name.ToLower() == "korektor" && y.CaseType.Id == item.Id).Count() > 0).ToList();
			}
			var data = source.Select((User x) => new { x.Id, x.Username }).ToList();
			return ResponseJson("success", JsonSerialize(data));
		}

		[AuthorizeUser(Type = "Admin")]
		public ActionResult GetInvigilator(int Id = -1)
		{
			List<User> source = userRepository.Get((User x) => x.UserTypeDetails.Where((UserTypeDetail y) => y.UserType.Name == "Pengawas Ujian" && y.CertificationId == Id).Count() > 0).ToList();
			var data = source.Select((User x) => new { x.Id, x.Username }).ToList();
			return ResponseJson("success", JsonSerialize(data));
		}

		[AuthorizeUser(Type = "Admin")]
		public int GenerateExamCase(CaseSetting data, List<ExamSchedule> examschedules)
		{
			List<ExamCase> list = new List<ExamCase>();
			ExamSchedule examSchedule = examschedules.FirstOrDefault();
			DateTime date = DateTime.Now.Date;
			DateTime now = DateTime.Now;
			List<ExamCase> entities = examCaseRepository.Get((ExamCase x) => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.Id == examSchedule.Id).ToList();
			examCaseRepository.Delete(entities);
			Random random = new Random();
			int approve = 1;
			List<Case> collection = (from x in caseRepository.Get((Case x) => x.CaseMakerDetail.CaseMaking.CourseId == data.CourseId && x.CaseReviews.Count() > 0 && x.CaseMakerDetail.CaseMaking.CaseRole.Name.ToLower() == "soal ujian")
									 where x.CaseReviews.OrderBy((CaseReview y) => y.ReviewDate).LastOrDefault().Status == approve
									 where x.EfectiveStartDate.HasValue && x.EfectiveStartDate.Value <= DateTime.Now.Date
									 where !x.EfectiveEndDate.HasValue || (x.EfectiveEndDate.HasValue && x.EfectiveEndDate >= DateTime.Now.Date)
									 where !x.ExpiredDate.HasValue || (x.ExpiredDate.HasValue && x.ExpiredDate >= DateTime.Now.Date)
									 where x.ExamCases.Select((ExamCase y) => y.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule).Distinct().Count() < (x.Duration ?? 0)
									 select x).ToList();
			foreach (ExamSchedule item in examschedules.ToList())
			{
				foreach (ExamScheduleRegistrationDetail item2 in item.ExamScheduleLocations.SelectMany((ExamScheduleLocation x) => x.ExamScheduleRegistrationDetails).ToList())
				{
					List<Case> list2 = new List<Case>(collection);
					foreach (CaseSettingDetail i in data.CaseSettingDetails.ToList())
					{
						foreach (CaseSettingDetailDifficulty j in i.CaseSettingDetailDifficulties.ToList())
						{
							for (int k = 0; k < j.CaseCount; k++)
							{
								List<Case> source = list2.Where((Case x) => x.CaseMakerDetail.CaseMaking.CaseTypeId == i.CaseTypeId && x.CaseDifficultyId == j.CaseDifficultyId).ToList();
								int num = source.Select((Case x) => x.SyllabusSubMaterial.Syllabu).Distinct().Count();
								if (num <= 0)
								{
									return -1;
								}
								Syllabu syllabus = (from x in source.Select((Case x) => x.SyllabusSubMaterial.Syllabu).Distinct()
													orderby x.Id
													select x).ElementAt(k % num);
								num = (from x in source
									   select x.SyllabusSubMaterial into x
									   where x.SyllabusId == syllabus.Id
									   select x).Distinct().Count();
								if (num <= 0)
								{
									return -1;
								}
								int index = random.Next(num);
								int subMaterialId = (from x in source
													 select x.SyllabusSubMaterial into x
													 where x.SyllabusId == syllabus.Id
													 select x).Distinct().ElementAt(index).Id;
								List<Case> list3 = source.Where((Case x) => x.SyllabusSubMaterialId == subMaterialId).ToList();
								if (list3.Count <= 0)
								{
									return -1;
								}
								int index2 = random.Next(list3.Count);
								Case c = list3.ElementAt(index2);
								c = GetParent(c, list);
								list.Add(new ExamCase
								{
									CaseId = c.Id,
									ExamScheduleRegistrationDetailId = item2.Id,
									GeneratedAt = now
								});
								list2.Remove(c);
							}
						}
					}
				}
			}
			now = DateTime.Now;
			foreach (ExamCase item3 in list)
			{
				item3.GeneratedAt = now;
			}
			examCaseRepository.Add(list);
			return 0;
		}

		public List<List<ExamCase>> Knapsack(int[] w, List<Case> cases)
		{
			int num = cases.Count();
			List<List<ExamCase>>[,,,] array = new List<List<ExamCase>>[num + 1, w[0] + 1, w[1] + 1, w[2] + 1];
			for (int i = 0; i <= num; i++)
			{
				for (int j = 0; j <= w[0]; j++)
				{
					for (int k = 0; k <= w[1]; k++)
					{
						for (int l = 0; l <= w[2]; l++)
						{
							array[i, j, k, l] = new List<List<ExamCase>>();
							if (i == 0 || (j == 0 && k == 0 && l == 0))
							{
								continue;
							}
							Case parent = GetParent(cases[i - 1]);
							int[] array2 = BundleCount(parent);
							if (array2[0] <= j && array2[1] <= k && array2[2] <= l)
							{
								List<List<ExamCase>> list = array[i - 1, j - array2[0], k - array2[1], l - array2[2]];
								List<ExamCase> list2 = new List<ExamCase>();
								list2.AddRange(GetBundle(parent, -1, DateTime.Now));
								if (list.Count() <= 0)
								{
									array[i, j, k, l].Add(list2);
								}
								else
								{
									foreach (List<ExamCase> item in list)
									{
										item.AddRange(list2);
										List<Case> source = item.Select((ExamCase x) => caseRepository.Find(x.CaseId)).ToList();
										if (source.Where((Case x) => x.CaseDifficultyId == 108).Count() <= w[0] && source.Where((Case x) => x.CaseDifficultyId == 109).Count() <= w[1] && source.Where((Case x) => x.CaseDifficultyId == 110).Count() <= w[2])
										{
											array[i, j, k, l].Add(item);
										}
									}
								}
								if (array[i - 1, j, k, l].Count() > 0)
								{
									array[i, j, k, l].AddRange(array[i - 1, j, k, l]);
								}
							}
							else
							{
								array[i, j, k, l] = array[i - 1, j, k, l];
							}
						}
					}
				}
			}
			return array[num, w[0], w[1], w[2]];
		}

		[AuthorizeUser(Type = "Admin")]
		public int GenerateExamCaseNew(CaseSetting data, List<ExamSchedule> examschedules)
		{
			List<ExamCase> list = new List<ExamCase>();
			DateTime date = DateTime.Now.Date;
			DateTime now = DateTime.Now;
			List<ExamCase> entities = examschedules.SelectMany((ExamSchedule examSchedule) => examSchedule.ExamScheduleLocations).SelectMany((ExamScheduleLocation examScheduleLocation) => examScheduleLocation.ExamScheduleRegistrationDetails).SelectMany((ExamScheduleRegistrationDetail registrationDetail) => registrationDetail.ExamCases)
				.ToList();
			examCaseRepository.Delete(entities);
			Random random = new Random();
			int approve = 1;
			DateTime todayDate = DateTime.Now.Date;
			List<Case> collection = (from x in caseRepository.Get((Case x) => x.CaseMakerDetail.CaseMaking.CourseId == data.CourseId && x.CaseReviews.Count() > 0 && x.CaseMakerDetail.CaseMaking.CaseRole.Name.ToLower() == "soal ujian" && x.EfectiveStartDate.HasValue && x.EfectiveStartDate.Value <= todayDate && (!x.EfectiveEndDate.HasValue || (x.EfectiveEndDate.HasValue && x.EfectiveEndDate >= todayDate)) && (!x.ExpiredDate.HasValue || (x.ExpiredDate.HasValue && x.ExpiredDate >= todayDate)))
									 where x.CaseReviews.OrderBy((CaseReview y) => y.ReviewDate).LastOrDefault().Status == approve && x.ExamCases.Select((ExamCase y) => y.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule).Distinct().Count() < (x.Duration ?? 0)
									 select x).ToList();
			foreach (ExamSchedule item2 in examschedules.ToList())
			{
				List<ExamScheduleRegistrationDetail> list2 = item2.ExamScheduleLocations.SelectMany((ExamScheduleLocation x) => x.ExamScheduleRegistrationDetails).ToList();
				foreach (ExamScheduleRegistrationDetail i in list2)
				{
					ExamScheduleRegistrationDetail examScheduleRegistrationDetail = examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.Id == i.Id).FirstOrDefault();
					if (examScheduleRegistrationDetail == null || (examScheduleRegistrationDetail.ExamCases != null && examScheduleRegistrationDetail.ExamCases.Count() > 0))
					{
						continue;
					}
					List<ExamCase> list3 = new List<ExamCase>();
					List<Case> list4 = new List<Case>(collection);
					foreach (CaseSettingDetail j in data.CaseSettingDetails)
					{
						List<ExamCase> list5 = new List<ExamCase>();
						foreach (CaseSettingDetailDifficulty k in j.CaseSettingDetailDifficulties)
						{
							List<Case> list6 = list4.Where((Case x) => x.CaseMakerDetail.CaseMaking.CaseTypeId == j.CaseTypeId && x.CaseDifficultyId == k.CaseDifficultyId).ToList();
							List<ExamCase> list7 = new List<ExamCase>();
							int num;
							for (num = 0; num < k.CaseCount; num++)
							{
								int num2 = list6.Select((Case x) => x.SyllabusSubMaterial.Syllabu).Distinct().Count();
								if (num2 <= 0)
								{
									return -1;
								}
								Syllabu syllabus = (from x in list6.Select((Case x) => x.SyllabusSubMaterial.Syllabu).Distinct()
													orderby x.Id
													select x).ElementAt(num % num2);
								num2 = (from x in list6
										select x.SyllabusSubMaterial into x
										where x.SyllabusId == syllabus.Id
										select x).Distinct().Count();
								if (num2 <= 0)
								{
									return -1;
								}
								int index = random.Next(num2);
								int subMaterialId = (from x in list6
													 select x.SyllabusSubMaterial into x
													 where x.SyllabusId == syllabus.Id
													 select x).Distinct().ElementAt(index).Id;
								List<Case> list8 = list6.Where((Case x) => x.SyllabusSubMaterialId == subMaterialId).ToList();
								if (list8.Count <= 0)
								{
									return -1;
								}
								int index2 = random.Next(list8.Count);
								Case c = list8.ElementAt(index2);
								List<ExamCase> list9 = GetBundle(GetParent(c), i.Id, DateTime.Now);
								if (list9.Count() > k.CaseCount - num)
								{
									int num3 = list9.Count() - (k.CaseCount - num);
									List<Case> singleCase = (from x in list7
															 select caseRepository.Find(x.CaseId) into x
															 where (x.Case1 == null || x.Case1.Count() <= 0) && x.Case2 == null
															 select x).ToList();
									if (num3 > singleCase.Count())
									{
										list9 = list9.Take(k.CaseCount - num).ToList();
									}
									else
									{
										int l;
										for (l = 0; l < num3; l++)
										{
											ExamCase examCase = list7.Where((ExamCase x) => x.CaseId == singleCase.ElementAt(l).Id).FirstOrDefault();
											if (examCase != null)
											{
												list7.Remove(examCase);
											}
										}
									}
								}
								list7.AddRange(list9);
								num += list9.Count() - 1;
								foreach (ExamCase item in list9)
								{
									Case @case = list4.Where((Case x) => x.Id == item.CaseId).FirstOrDefault();
									if (@case != null)
									{
										list4.Remove(@case);
									}
									@case = list6.Where((Case x) => x.Id == item.CaseId).FirstOrDefault();
									if (@case != null)
									{
										list6.Remove(@case);
									}
								}
							}
							list5.AddRange(list7);
						}
						list3.AddRange(list5);
					}
					list.AddRange(list3);
				}
			}
			examCaseRepository.Add(list);
			return 0;
		}

		[AuthorizeUser(Type = "Admin")]
		private int Over(CaseSettingDetail detail, int difficultyId, List<ExamCase> caseToAdd)
		{
			int num = detail.CaseSettingDetailDifficulties.Where((CaseSettingDetailDifficulty y) => y.CaseDifficultyId == difficultyId).FirstOrDefault()?.CaseCount ?? 0;
			int num2 = (from x in caseToAdd
						select caseRepository.Find(x.CaseId) into x
						where x.CaseDifficultyId == difficultyId && x.CaseMakerDetail.CaseMaking.CaseTypeId == detail.CaseTypeId
						select x).Count();
			if (num2 - num >= 0)
			{
				return num2 - num;
			}
			return 0;
		}

		[AuthorizeUser(Type = "Admin")]
		private int Needs(CaseSettingDetail detail, int difficultyId, List<ExamCase> caseToAdd)
		{
			int num = detail.CaseSettingDetailDifficulties.Where((CaseSettingDetailDifficulty y) => y.CaseDifficultyId == difficultyId).FirstOrDefault()?.CaseCount ?? 0;
			int num2 = (from x in caseToAdd
						select caseRepository.Find(x.CaseId) into x
						where x.CaseDifficultyId == difficultyId && x.CaseMakerDetail.CaseMaking.CaseTypeId == detail.CaseTypeId
						select x).Count();
			if (num - num2 >= 0)
			{
				return num - num2;
			}
			return 0;
		}

		[AuthorizeUser(Type = "Admin")]
		private List<ExamCase> GetBundle(Case c, int regisDetailId, DateTime todayTime)
		{
			List<ExamCase> list = new List<ExamCase>();
			list.Add(new ExamCase
			{
				CaseId = c.Id,
				ExamScheduleRegistrationDetailId = regisDetailId,
				GeneratedAt = todayTime
			});
			foreach (Case item in c.Case1)
			{
				list.AddRange(GetBundle(item, regisDetailId, todayTime));
			}
			return list;
		}

		[AuthorizeUser(Type = "Admin")]
		private Case GetParent(Case c)
		{
			if (c.Case2 == null)
			{
				return c;
			}
			return GetParent(c.Case2);
		}

		[AuthorizeUser(Type = "Admin")]
		private int[] BundleCount(Case cas)
		{
			int[] array = new int[3];
			array[cas.CaseDifficultyId - 108]++;
			foreach (Case item in cas.Case1)
			{
				int[] array2 = BundleCount(item);
				for (int i = 0; i < 3; i++)
				{
					array[i] += array2[i];
				}
			}
			return array;
		}

		[AuthorizeUser(Type = "Admin")]
		public Case GetParent(Case c, List<ExamCase> cases)
		{
			if (c.GroupId.HasValue && cases.Where((ExamCase x) => x.CaseId == c.GroupId).Count() <= 0)
			{
				return GetParent(c.Case2, cases);
			}
			return c;
		}

		[AuthorizeUser(Type = "Admin")]
		public ActionResult GetEndTime(int courseId, TimeSpan start)
		{
			int minutes = caseSettingRepository.Get((CaseSetting x) => x.CourseId == courseId && x.ValidTo == null).SelectMany((CaseSetting x) => x.CaseSettingDetails).Sum((CaseSettingDetail x) => x.Duration);
			TimeSpan self = start.Add(new TimeSpan(0, minutes, 0));
			return ResponseJson("success", self.ToTime());
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Tutor")]
		public ActionResult GetLocations(int id)
		{
			if (id == 0)
			{
				List<object> data = new List<object>();
				return ResponseJson("success", JsonSerialize(data));
			}
			int userId = CurrUser().Id;
			var data2 = from x in examScheduleRepository.GetLocations((ExamScheduleLocation x) => x.ExamScheduleId == id && x.ExamScheduleLocationInvigilators.Where((ExamScheduleLocationInvigilator y) => y.UserId == userId).Count() > 0)
						select new
						{
							Id = x.Id,
							Location = new { x.Location.Name }
						};
			string message = JsonSerialize(data2);
			return ResponseJson("success", message);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult GetCourses(int id)
		{
			List<Course> source = (from x in examScheduleRepository.Get()
								   where id == 0 || x.Course.CertificationId == id
								   select x.Course).Distinct().ToList();
			source = source.Select((Course x) => new Course
			{
				Id = x.Id,
				Name = x.Name
			}).ToList();
			return ResponseJson("select", JsonSerialize(source));
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult GetPeriods(int id, int courseId)
		{
			List<Period> source = (from x in examScheduleRepository.Get()
								   where id == 0 || (x.Course.CertificationId == id && courseId == 0) || x.CourseId == courseId
								   select x.Period).Distinct().ToList();
			source = source.Select((Period x) => new Period
			{
				Id = x.Id,
				Name = x.Name
			}).ToList();
			return ResponseJson("select", JsonSerialize(source));
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult GetExamDates(int id, int periodId, int courseId)
		{
			List<DateTime> source = (from x in examScheduleRepository.Get()
									 where id == 0 || (x.Course.CertificationId == id && courseId == 0) || (x.CourseId == courseId && periodId == 0) || x.PeriodId == periodId
									 where x.ExamDate.AddMinutes(x.StartTime.TotalMinutes) <= DateTime.Now
									 select x.ExamDate).Distinct().ToList();
			var data = source.Select((DateTime x) => new
			{
				Id = x.ToString("dd MMMM yyyy"),
				Name = x.ToString("dd MMMM yyyy")
			}).ToList();
			return ResponseJson("select", JsonSerialize(data));
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult ContinueExam(int detailId)
		{
			ExamLog examLog = examLogRepository.Get((ExamLog x) => x.ExamScheduleRegistrationDetailId == detailId && x.StatusId == 4).LastOrDefault();
			if (examLog != null)
			{
				examLogRepository.Delete(examLog);
			}
			return ResponseJson("success", "Peserta bisa melanjutkan ujian");
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Tutor")]
		public ActionResult GetAbsent(int locationId)
		{
			var data = from x in examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleLocationId == locationId)
					   select new
					   {
						   detailId = x.Id,
						   email = x.ExamScheduleRegistration.MemberId,
						   status = ((x.ExamLogs.Count() <= 0) ? "Belum ujian" : ((x.ExamLogs.Where((ExamLog y) => y.StatusId == 3).Count() <= 0) ? "Sudah siap ujian" : ((x.ExamLogs.Where((ExamLog y) => y.StatusId == 4).Count() <= 0) ? "Sudah ujian" : "Sudah selesai ujian")))
					   };
			return ResponseJson("success", JsonSerialize(data));
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult ResetLoginExam(string memberId)
		{
			LoginExam loginExam = loginExamRepository.Get((LoginExam x) => x.MemberId == memberId).LastOrDefault();
			if (loginExam != null)
			{
				loginExamRepository.Delete(loginExam);
			}
			return ResponseJson("success", "Peserta bisa melanjutkan ujian");
		}
	}
}
