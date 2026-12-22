using System;
using System.Collections.Generic;
using System;
using System.Data.Entity;
using System.Data.SqlClient;
using System.Linq;
using System.Net.Mail;
using System.Threading.Tasks;
using System.Web.Mvc;
using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Extensions;
using IAICertification.Helpers;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.ExamScheduleRegistration;
using IAICertification.WebServices;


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
			return (Member)base.Session[Key.MEMBER];
		}

		[AuthorizeUser(Type = "Member")]
		public async Task<ActionResult> Index()
		{
			string memberId = Member().Id;
			List<ExamScheduleLocation> source = (from x in examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleRegistration.MemberId == memberId)
												 select x.ExamScheduleLocation).Distinct().ToList();
			IndexViewModel data = new IndexViewModel
			{
				Certifications = source.Select((ExamScheduleLocation x) => x.ExamSchedule.Course.Certification).Distinct().ToList(),
				Dates = source.Select((ExamScheduleLocation x) => x.ExamSchedule.ExamDate.ToString("dd MMMM yyyy")).Distinct().ToDictionary((string x) => x, (string x) => x),
				Periods = source.Select((ExamScheduleLocation x) => x.ExamSchedule.Period).Distinct().ToList(),
				Locations = source.Select((ExamScheduleLocation x) => x.Location).Distinct().ToList(),
				Times = source.Select((ExamScheduleLocation x) => x.ExamSchedule.StartTime.ToTime() + " - " + x.ExamSchedule.EndTime.ToTime()).Distinct().ToDictionary((string x) => x, (string x) => x),
				Statuses = new Dictionary<int, string>
			{
				{ 1, "Diterima" },
				{ -1, "Ditolak" },
				{ -2, "Belum Diverifikasi" }
			},
				ExamMemberId = ((certificationRepository.GetMembers((CertificationMember x) => x.MemberId == memberId).Count() <= 0) ? "-" : certificationRepository.GetMembers((CertificationMember x) => x.MemberId == memberId).LastOrDefault().ExamMemberId),
				Request = base.Request
			};
			IndexViewModel indexViewModel = data;
			indexViewModel.Regions = await regionRepository.GetByLocations(base.Request, data.Locations);
			data.Member = Member();
			data.ExamScheduleRegistrations = examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleRegistration.MemberId == memberId).ToList();
			SearchMyExamScheduleViewModel temp;
			if ((temp = (SearchMyExamScheduleViewModel)base.Session[Key.SEARCH_MY_EXAM_SCHEDULE]) != null)
			{
				data.ExamScheduleRegistrations = (from x in examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleRegistration.MemberId == memberId && ((temp.CertificationId == 0) ? true : (x.ExamScheduleLocation.ExamSchedule.Course.CertificationId == temp.CertificationId)) && ((temp.LocationId == 0) ? true : (x.ExamScheduleLocation.LocationId == temp.LocationId)) && ((temp.PeriodId == 0) ? true : (x.ExamScheduleLocation.ExamSchedule.PeriodId == temp.PeriodId)) && ((temp.RegionId == -1) ? true : (x.ExamScheduleLocation.Location.RegionId == temp.RegionId)))
												  where (temp.Date == null || x.ExamScheduleLocation.ExamSchedule.ExamDate.ToString("dd MMMM yyyy") == temp.Date) && (temp.Time == null || x.ExamScheduleLocation.ExamSchedule.StartTime.ToTime() + " - " + x.ExamScheduleLocation.ExamSchedule.EndTime.ToTime() == temp.Time)
												  where temp.StatusId == 0 || ((temp.StatusId != -2) ? (x.ExamScheduleVerifications.Count() > 0 && x.ExamScheduleVerifications.OrderByDescending((ExamScheduleVerification y) => y.Date).FirstOrDefault().Approved == temp.StatusId) : (x.ExamScheduleVerifications.Count() == 0))
												  select x).ToList();
				base.TempData["Certification"] = temp.CertificationId;
				base.TempData["Location"] = temp.LocationId;
				base.TempData["Period"] = temp.PeriodId;
				base.TempData["Region"] = temp.RegionId;
				base.TempData["Date"] = temp.Date;
				base.TempData["Status"] = temp.StatusId;
				base.TempData["Time"] = temp.Time;
				base.Session[Key.SEARCH_MY_EXAM_SCHEDULE] = null;
			}
			await data.GetPaymentStatus(data.ExamScheduleRegistrations);
			return View(data);
		}

		[AuthorizeUser(Type = "Member")]
		public async Task<ActionResult> Create()
		{
			string memberId = Member().Id;
			DateTime start = DateTime.Now;
			var scheduleQuery = GetOpenExamScheduleLocations(memberId, start);
			List<Location> locations = scheduleQuery.Select(x => x.Location).Distinct().ToList();
			CreateViewModel data = new CreateViewModel
			{
				MemberId = ((Member().MemberId == null || Member().MemberId == "") ? "" : Member().MemberId),
				MemberEmailIAI = memberId,
				Certifications = scheduleQuery.Select(x => x.ExamSchedule.Course.Certification).Distinct().ToList(),
				MembershipTypes = DatabaseRepository.GetInstance().CertificationMembershipTypes.Where(x => scheduleQuery.Select(y => y.ExamSchedule.Course.CertificationId).Contains(x.CertificationId)).Select(x => x.MembershipType).Distinct().ToList(),
				Periods = scheduleQuery.Select(x => x.ExamSchedule.Period).Distinct().ToList(),
				Locations = locations,
				ExamSchedules = new List<ExamScheduleLocation>()
			};
			CreateViewModel createViewModel = data;
			createViewModel.Regions = await regionRepository.GetByLocations(base.Request, data.Locations);
			base.Session["EXAM_SCHEDULE_REGISTRATION_REGIONS"] = data.Regions.ToDictionary(x => x.Id, x => x.Name);
			SearchExamScheduleViewModel temp;
			if ((temp = (SearchExamScheduleViewModel)base.Session[Key.SEARCH_EXAM_SCHEDULE]) != null)
			{
				data.Documents = documentTypeRepository.Get((DocumentType x) => x.Certifications.Where((Certification y) => y.Id == temp.CertificationId).Count() > 0).ToList();
				base.TempData["Certification"] = temp.CertificationId;
				base.TempData["Location"] = temp.LocationId;
				base.TempData["MembershipType"] = temp.MembershipTypeId;
				base.TempData["Period"] = temp.PeriodId;
				base.TempData["Region"] = temp.RegionId;
				base.Session[Key.SEARCH_EXAM_SCHEDULE] = null;
			}
			return View(data);
		}

		private IQueryable<ExamScheduleLocation> GetOpenExamScheduleLocations(string memberId, DateTime start)
		{
			var db = DatabaseRepository.GetInstance();
			var registrations = db.ExamScheduleRegistrationDetails.Where(x => x.ExamScheduleRegistration.MemberId == memberId);
			return db.ExamScheduleLocations.Where(x => x.ExamSchedule.ExamDate > start
				&& !x.ExamScheduleRegistrationDetails.Any(y => y.ExamScheduleRegistration.MemberId == memberId)
				&& !registrations.Any(y => y.ExamScheduleLocation.ExamSchedule.CourseId == x.ExamSchedule.CourseId
					&& y.ExamScheduleLocation.ExamSchedule.ExamDate >= start));
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Member")]
		public async Task<ActionResult> Data(int draw = 1, int start = 0, int length = 10, int MembershipTypeId = 0, int CertificationId = 0, int PeriodId = 0, int RegionId = -1, int LocationId = 0)
		{
			string memberId = Member().Id;
			var db = DatabaseRepository.GetInstance();
			var query = from location in GetOpenExamScheduleLocations(memberId, DateTime.Now)
						from membership in location.ExamSchedule.Course.Certification.CertificationMembershipTypes
						where (MembershipTypeId == 0 || membership.MembershipTypeId == MembershipTypeId)
							&& (CertificationId == 0 || location.ExamSchedule.Course.CertificationId == CertificationId)
							&& (PeriodId == 0 || location.ExamSchedule.PeriodId == PeriodId)
							&& (RegionId == -1 || location.Location.RegionId == RegionId)
							&& (LocationId == 0 || location.LocationId == LocationId)
						select new { Location = location, Membership = membership.MembershipType };

			int recordsTotal = query.Count();
			string search = Request.Form["search[value]"];
			if (!String.IsNullOrWhiteSpace(search))
				query = query.Where(x => x.Location.ExamSchedule.Course.Certification.Name.Contains(search)
					|| x.Location.ExamSchedule.Course.Name.Contains(search) || x.Membership.Name.Contains(search)
					|| x.Location.Location.Name.Contains(search));
			int recordsFiltered = String.IsNullOrWhiteSpace(search) ? recordsTotal : query.Count();
			bool descending = String.Equals(Request.Form["order[0][dir]"], "desc", StringComparison.OrdinalIgnoreCase);
			switch (Request.Form["order[0][column]"])
			{
				case "0": query = descending ? query.OrderByDescending(x => x.Location.ExamSchedule.Course.Certification.Name) : query.OrderBy(x => x.Location.ExamSchedule.Course.Certification.Name); break;
				case "1": query = descending ? query.OrderByDescending(x => x.Location.ExamSchedule.Course.Name) : query.OrderBy(x => x.Location.ExamSchedule.Course.Name); break;
				case "2": query = descending ? query.OrderByDescending(x => x.Membership.Name) : query.OrderBy(x => x.Membership.Name); break;
				case "4": query = descending ? query.OrderByDescending(x => x.Location.ExamSchedule.ExamDate) : query.OrderBy(x => x.Location.ExamSchedule.ExamDate); break;
				case "5": query = descending ? query.OrderByDescending(x => x.Location.ExamSchedule.StartTime) : query.OrderBy(x => x.Location.ExamSchedule.StartTime); break;
				case "7": query = descending ? query.OrderByDescending(x => x.Location.Location.Name) : query.OrderBy(x => x.Location.Location.Name); break;
				default: query = query.OrderBy(x => x.Location.ExamSchedule.ExamDate).ThenBy(x => x.Location.ExamSchedule.StartTime); break;
			}

			start = Math.Max(0, start);
			length = Math.Max(1, Math.Min(100, length));
			var page = query.Skip(start).Take(length).Select(x => new
			{
				LocationId = x.Location.Id,
				CourseId = x.Location.ExamSchedule.CourseId,
				CertificationId = x.Location.ExamSchedule.Course.CertificationId,
				Certification = x.Location.ExamSchedule.Course.Certification.Name,
				Course = x.Location.ExamSchedule.Course.Name,
				MembershipTypeId = x.Membership.Id,
				MembershipType = x.Membership.Name,
				ExamDate = x.Location.ExamSchedule.ExamDate,
				StartTime = x.Location.ExamSchedule.StartTime,
				EndTime = x.Location.ExamSchedule.EndTime,
				RegionId = x.Location.Location.RegionId,
				Location = x.Location.Location.Name
			}).ToList();
			CreateViewModel viewModel = new CreateViewModel { MemberEmailIAI = memberId };
			Dictionary<int, string> statuses = viewModel.GetStatuses(page.Select(x => x.CourseId).Distinct().ToList(), memberId);

			Dictionary<int, string> regionNames = base.Session["EXAM_SCHEDULE_REGISTRATION_ALL_REGIONS"] as Dictionary<int, string>;
			if (regionNames == null)
			{
				regionNames = (await RegionWebService.GetInstance().GetRegion(Request)).ToDictionary(x => x.Id, x => x.Name);
				if (regionNames.Count > 0)
					base.Session["EXAM_SCHEDULE_REGISTRATION_ALL_REGIONS"] = regionNames;
			}
			var rows = page.Select(x =>
			{
				string regionName = regionNames.ContainsKey(x.RegionId) ? regionNames[x.RegionId] : "";
				return new
				{
					certificationId = x.CertificationId,
					certification = x.Certification,
					course = x.Course,
					membershipTypeId = x.MembershipTypeId,
					membershipType = x.MembershipType,
					status = statuses.ContainsKey(x.CourseId) ? statuses[x.CourseId] : "Status tidak tersedia",
					examDate = x.ExamDate.ToString("dd MMMM yyyy"),
					time = x.StartTime.ToTime() + " - " + x.EndTime.ToTime(),
					region = regionName,
					location = x.Location,
					id = x.LocationId
				};
			}).ToList();
			return Json(new { draw, recordsTotal, recordsFiltered, data = rows });
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Member")]
		public async Task<ActionResult> GetNeededDocuments(int Id)
		{
			string memberId = Member().Id;
			var db = DatabaseRepository.GetInstance();

			var types = await db.Certifications.AsNoTracking()
				.Where(x => x.Id == Id)
				.SelectMany(x => x.DocumentTypes)
				.Select(x => new { x.Id, x.Name })
				.ToListAsync();

			var documents = await db.Documents.AsNoTracking()
				.Where(x => x.MemberId == memberId && x.CertificationId == Id)
				.Select(x => new
				{
					x.Id,
					x.DocumentTypeId,
					x.Path,
					x.UploadedDate,
					Approved = x.DocumentVerifications.OrderByDescending(v => v.Date)
						.ThenByDescending(v => v.Id).Select(v => (int?)v.Approved).FirstOrDefault()
				})
				.ToListAsync();

			var latestDocuments = documents.GroupBy(x => x.DocumentTypeId)
				.ToDictionary(x => x.Key, x => x.OrderByDescending(d => d.UploadedDate)
					.ThenByDescending(d => d.Id).First());

			var data = types.Select(x =>
			{
				latestDocuments.TryGetValue(x.Id, out var document);
				return new
				{
					x.Id,
					x.Name,
					Status = document == null ? "" : !document.Approved.HasValue ? "Belum Diverifikasi"
						: document.Approved.Value == -1 ? "Ditolak" : "Diterima",
					Download = document == null ? "" : "/Files/" + document.Path,
					UploadDate = document == null ? "" : document.UploadedDate.ToString("dd MMMM yyyy")
				};
			}).ToList();

			return ResponseJson("success", JsonSerialize(data));
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Member")]
		public async Task<ActionResult> GetRegistrationSpecification(SearchExamScheduleViewModel temp)
		{
			string memberId = Member().Id;
			DateTime start = DateTime.Now;
			List<ExamScheduleLocation> source = (from x in examScheduleRepository.GetLocations((ExamScheduleLocation x) => x.ExamSchedule.ExamDate > start)
												 where (from y in examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail y) => y.ExamScheduleRegistration.MemberId == memberId && y.ExamScheduleLocation.ExamSchedule.CourseId == x.ExamSchedule.CourseId)
														where y.ExamScheduleLocation.ExamSchedule.ExamDate.Add(y.ExamScheduleLocation.ExamSchedule.EndTime) >= DateTime.Now
														where y.ExamScheduleVerifications.LastOrDefault() == null || y.ExamScheduleVerifications.LastOrDefault().Approved == 1
														select y).Count() <= 0
												 select x).Distinct().ToList();
			source.Where((ExamScheduleLocation x) => (temp.CertificationId == 0 || x.ExamSchedule.Course.CertificationId == temp.CertificationId) && (temp.PeriodId == 0 || x.ExamSchedule.PeriodId == temp.PeriodId) && (temp.RegionId == -1 || x.Location.RegionId == temp.RegionId) && (temp.LocationId == 0 || x.LocationId == temp.LocationId)).Distinct().ToList();
			CreateViewModel data = new CreateViewModel
			{
				Certifications = (from x in (from x in source
											 where x.ExamSchedule.Course.Certification.CertificationMembershipTypes.Where((CertificationMembershipType y) => temp.MembershipTypeId == 0 || y.MembershipTypeId == temp.MembershipTypeId).Count() > 0
											 select x.ExamSchedule.Course.Certification).Distinct()
								  select new Certification
								  {
									  Id = x.Id,
									  Name = x.Name
								  }).ToList(),
				MembershipTypes = (from x in source.Where((ExamScheduleLocation x) => x.ExamSchedule.Course.Certification.CertificationMembershipTypes.Where((CertificationMembershipType y) => temp.CertificationId == 0 || y.CertificationId == temp.CertificationId).Count() > 0).SelectMany((ExamScheduleLocation x) => x.ExamSchedule.Course.Certification.CertificationMembershipTypes.Select((CertificationMembershipType y) => y.MembershipType).Distinct().ToList()).Distinct()
								   select new MembershipType
								   {
									   Id = x.Id,
									   Name = x.Name
								   }).ToList(),
				Periods = (from x in (from x in source.Where((ExamScheduleLocation x) => (temp.CertificationId == 0 || x.ExamSchedule.Course.CertificationId == temp.CertificationId) && (temp.RegionId == -1 || x.Location.RegionId == temp.RegionId) && (temp.LocationId == 0 || x.LocationId == temp.LocationId)).Distinct().ToList()
									  select x.ExamSchedule.Period).Distinct()
						   select new Period
						   {
							   Id = x.Id,
							   Name = x.Name
						   }).ToList(),
				Locations = (from x in (from x in source.Where((ExamScheduleLocation x) => (temp.CertificationId == 0 || x.ExamSchedule.Course.CertificationId == temp.CertificationId) && (temp.PeriodId == 0 || x.ExamSchedule.PeriodId == temp.PeriodId) && (temp.RegionId == -1 || x.Location.RegionId == temp.RegionId)).Distinct().ToList()
										select x.Location).Distinct().ToList()
							 select new Location
							 {
								 Id = x.Id,
								 Name = x.Name,
								 RegionId = x.RegionId
							 }).ToList()
			};
			CreateViewModel createViewModel = data;
			createViewModel.Regions = await regionRepository.GetByLocations(base.Request, (from x in (from x in source.Where((ExamScheduleLocation x) => (temp.CertificationId == 0 || x.ExamSchedule.Course.CertificationId == temp.CertificationId) && (temp.PeriodId == 0 || x.ExamSchedule.PeriodId == temp.PeriodId) && (temp.LocationId == 0 || x.LocationId == temp.LocationId)).Distinct().ToList()
																									  select x.Location).Distinct().ToList()
																						   select new Location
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
			List<ExamScheduleLocation> source = (from x in examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleRegistration.MemberId == memberId)
												 select x.ExamScheduleLocation).Distinct().ToList();
			(from x in source
			 where (temp.CertificationId == 0 || x.ExamSchedule.Course.CertificationId == temp.CertificationId) && (temp.LocationId == 0 || x.LocationId == temp.LocationId) && (temp.PeriodId == 0 || x.ExamSchedule.PeriodId == temp.PeriodId) && (temp.RegionId == -1 || x.Location.RegionId == temp.RegionId)
			 where (temp.Date == "0" || x.ExamSchedule.ExamDate.ToString("dd MMMM yyyy") == temp.Date) && (temp.Time == "0" || x.ExamSchedule.StartTime.ToTime() + " - " + x.ExamSchedule.EndTime.ToTime() == temp.Time)
			 select x).Distinct().ToList();
			IndexViewModel data = new IndexViewModel
			{
				Certifications = (from x in source.Select((ExamScheduleLocation x) => x.ExamSchedule.Course.Certification).Distinct()
								  select new Certification
								  {
									  Id = x.Id,
									  Name = x.Name
								  }).ToList(),
				Dates = (from x in (from x in (from x in source
											   where (temp.CertificationId == 0 || x.ExamSchedule.Course.CertificationId == temp.CertificationId) && (temp.LocationId == 0 || x.LocationId == temp.LocationId) && (temp.PeriodId == 0 || x.ExamSchedule.PeriodId == temp.PeriodId) && (temp.RegionId == -1 || x.Location.RegionId == temp.RegionId)
											   where temp.Time == "0" || x.ExamSchedule.StartTime.ToTime() + " - " + x.ExamSchedule.EndTime.ToTime() == temp.Time
											   select x).Distinct().ToList()
									select x.ExamSchedule.ExamDate.ToString("dd MMMM yyyy")).Distinct()
						 select (x)).ToDictionary((string x) => x, (string x) => x),
				Periods = (from x in (from x in source
									  where temp.CertificationId == 0 || x.ExamSchedule.Course.CertificationId == temp.CertificationId
									  select x.ExamSchedule.Period).Distinct()
						   select new Period
						   {
							   Id = x.Id,
							   Name = x.Name
						   }).ToList(),
				Locations = (from x in (from x in (from x in source
												   where (temp.CertificationId == 0 || x.ExamSchedule.Course.CertificationId == temp.CertificationId) && (temp.PeriodId == 0 || x.ExamSchedule.PeriodId == temp.PeriodId) && (temp.RegionId == -1 || x.Location.RegionId == temp.RegionId)
												   where (temp.Date == "0" || x.ExamSchedule.ExamDate.ToString("dd MMMM yyyy") == temp.Date) && (temp.Time == "0" || x.ExamSchedule.StartTime.ToTime() + " - " + x.ExamSchedule.EndTime.ToTime() == temp.Time)
												   select x).Distinct().ToList()
										select x.Location).Distinct()
							 select new Location
							 {
								 Id = x.Id,
								 Name = x.Name,
								 RegionId = x.RegionId
							 }).ToList(),
				Times = (from x in (from x in (from x in source
											   where (temp.CertificationId == 0 || x.ExamSchedule.Course.CertificationId == temp.CertificationId) && (temp.LocationId == 0 || x.LocationId == temp.LocationId) && (temp.PeriodId == 0 || x.ExamSchedule.PeriodId == temp.PeriodId) && (temp.RegionId == -1 || x.Location.RegionId == temp.RegionId)
											   where temp.Date == "0" || x.ExamSchedule.ExamDate.ToString("dd MMMM yyyy") == temp.Date
											   select x).Distinct().ToList()
									select x.ExamSchedule.StartTime.ToTime() + " - " + x.ExamSchedule.EndTime.ToTime()).Distinct()
						 select (x)).ToDictionary((string x) => x, (string x) => x)
			};
			IndexViewModel indexViewModel = data;
			indexViewModel.Regions = await regionRepository.GetByLocations(base.Request, (from x in (from x in (from x in source
																												where (temp.CertificationId == 0 || x.ExamSchedule.Course.CertificationId == temp.CertificationId) && (temp.LocationId == 0 || x.LocationId == temp.LocationId) && (temp.PeriodId == 0 || x.ExamSchedule.PeriodId == temp.PeriodId)
																												where (temp.Date == "0" || x.ExamSchedule.ExamDate.ToString("dd MMMM yyyy") == temp.Date) && (temp.Time == "0" || x.ExamSchedule.StartTime.ToTime() + " - " + x.ExamSchedule.EndTime.ToTime() == temp.Time)
																												select x).Distinct().ToList()
																									 select x.Location).Distinct()
																						  select new Location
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
			List<DocumentVerification> source = documentRepository.Find(id).DocumentVerifications.OrderByDescending((DocumentVerification x) => x.Date).ToList();
			if (source.Count() != 0)
			{
				return source.FirstOrDefault().Approved;
			}
			return 0;
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Member")]
		public ActionResult SearchMyExamSchedule(SearchMyExamScheduleViewModel data)
		{
			base.Session[Key.SEARCH_MY_EXAM_SCHEDULE] = data;
			return ResponseJson("redirect", base.Url.Action("Index"));
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Member")]
		public ActionResult SearchExamSchedule(SearchExamScheduleViewModel data)
		{
			base.Session[Key.SEARCH_EXAM_SCHEDULE] = data;
			return ResponseJson("redirect", base.Url.Action("Create"));
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Member")]
		public ActionResult CreateValidation(CreatePostViewModel data)
		{
			Member member = Member();
			if ((from x in data.Ids
				 where x.Value
				 select x.Key into x
				 where examScheduleRepository.GetLocations((ExamScheduleLocation y) => y.Id == x).FirstOrDefault().ExamSchedule.Course.Certification.Requirement == 1
				 select x).Count() > 0 && (member.ExpiredDate == null || member.ExpiredDate == "" || DateTime.ParseExact(member.ExpiredDate, "yyyyMMdd", null) < DateTime.Now.Date))
			{
				return ResponseJson("error", "Anda tidak dapat mendaftar karena anda bukan anggota aktif");
			}
			string memberId = member.Id;
			DateTime current = DateTime.Now;
			data.Ids = data.Ids.Where((KeyValuePair<int, bool> x) => x.Value).ToDictionary((KeyValuePair<int, bool> x) => x.Key, (KeyValuePair<int, bool> x) => x.Value);
			foreach (KeyValuePair<int, bool> item in data.Ids)
			{
				ExamScheduleLocation loc = examScheduleRepository.GetLocations((ExamScheduleLocation x) => x.Id == item.Key).FirstOrDefault();
				List<ExamScheduleLocation> source = (from x in examScheduleRepository.GetLocations((ExamScheduleLocation x) => x.Id != item.Key && x.ExamSchedule.CourseId == loc.ExamSchedule.CourseId)
													 where data.Ids.ContainsKey(x.Id)
													 select x).ToList();
				if (source.Count() > 0)
				{
					return ResponseJson("error", "Anda tidak bisa mendaftar lebih dari 1 jadwal untuk subjek ujian yang sama");
				}
				List<ExamScheduleLocation> source2 = (from x in examScheduleRepository.GetLocations((ExamScheduleLocation x) => x.Id != item.Key && x.ExamSchedule.ExamDate == loc.ExamSchedule.ExamDate && ((x.ExamSchedule.StartTime >= loc.ExamSchedule.StartTime && x.ExamSchedule.StartTime <= loc.ExamSchedule.EndTime) || (x.ExamSchedule.EndTime >= loc.ExamSchedule.StartTime && x.ExamSchedule.EndTime <= loc.ExamSchedule.EndTime) || (loc.ExamSchedule.StartTime >= x.ExamSchedule.StartTime && loc.ExamSchedule.StartTime <= x.ExamSchedule.EndTime) || (loc.ExamSchedule.EndTime >= x.ExamSchedule.StartTime && loc.ExamSchedule.EndTime <= x.ExamSchedule.EndTime)))
													  where data.Ids.ContainsKey(x.Id)
													  select x).ToList();
				List<ExamScheduleLocation> source3 = (from x in examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleRegistration.MemberId == memberId)
													  select x.ExamScheduleLocation into x
													  where x.ExamSchedule.ExamDate == loc.ExamSchedule.ExamDate && ((x.ExamSchedule.StartTime >= loc.ExamSchedule.StartTime && x.ExamSchedule.StartTime <= loc.ExamSchedule.EndTime) || (x.ExamSchedule.EndTime >= loc.ExamSchedule.StartTime && x.ExamSchedule.EndTime <= loc.ExamSchedule.EndTime) || (loc.ExamSchedule.StartTime >= x.ExamSchedule.StartTime && loc.ExamSchedule.StartTime <= x.ExamSchedule.EndTime) || (loc.ExamSchedule.EndTime >= x.ExamSchedule.StartTime && loc.ExamSchedule.EndTime <= x.ExamSchedule.EndTime))
													  select x).ToList();
				if (source2.Count() > 0 || source3.Count() > 0)
				{
					return ResponseJson("error", "Jadwal ujian yang dipilih berbenturan");
				}
				List<ExamScheduleLocation> source4 = (from x in examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleRegistration.MemberId == memberId)
													  where x.ExamScheduleVerifications.LastOrDefault() == null || x.ExamScheduleVerifications.LastOrDefault().Approved == 1
													  select x.ExamScheduleLocation into x
													  where x.ExamSchedule.CourseId == loc.ExamSchedule.CourseId && x.ExamSchedule.ExamDate.Add(x.ExamSchedule.EndTime) > current
													  select x).ToList();
				if (source4.Count() > 0)
				{
					return ResponseJson("error", "Anda sudah memiliki jadwal ujian mendatang dengan subjek ujian yang sama");
				}
				if (loc.ExamSchedule.Users.Select((User x) => x.EmailIAI).Contains(memberId))
				{
					return ResponseJson("error", "Anda tidak bisa mendaftar karena anda terdaftar sebagai korektor ujian yang didaftarkan");
				}
				if (loc.ExamScheduleLocationInvigilators.Select((ExamScheduleLocationInvigilator x) => x.User.EmailIAI).Contains(memberId))
				{
					return ResponseJson("error", "Anda tidak bisa mendaftar karena anda terdaftar sebagai pengawas ujian yang didaftarkan");
				}
			}
			int locationId = data.Ids.Keys.FirstOrDefault();
			ExamScheduleLocation selectedLocation = examScheduleRepository.GetLocations(x => x.Id == locationId).FirstOrDefault();
			if (selectedLocation == null)
				return ResponseJson("error", "Jadwal ujian tidak ditemukan.");
			CreateViewModel priceViewModel = new CreateViewModel { MemberEmailIAI = memberId };
			int certificationId = selectedLocation.ExamSchedule.Course.CertificationId;
			int courseId = selectedLocation.ExamSchedule.CourseId;
			bool packet = priceViewModel.IsPacket(memberId, certificationId, data.MembershipType, courseId);
			decimal price = packet
				? priceViewModel.GetPacketPrice(certificationId, data.MembershipType, memberId)
				: priceViewModel.GetPrice(data.MembershipType, courseId, memberId);
			if (price < 0)
				return ResponseJson("error", "Biaya ujian untuk jadwal ini belum tersedia. Silakan hubungi administrator.");
			string priceText = packet ? price.ToMoney() + " (Harga Paket)" : "Rp. " + price.ToMoney();
			return ResponseJson("success", JsonSerialize(new { priceText }));
		}

		private int SaveWithLocationQuota(ExamScheduleRegistration registration)
		{
			var db = DatabaseRepository.GetInstance();
			var requested = registration.ExamScheduleRegistrationDetails
				.GroupBy(x => x.ExamScheduleLocationId).OrderBy(x => x.Key).ToList();

			using (var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable))
			{
				foreach (var group in requested)
				{
					var closed = db.Database.SqlQuery<bool>(
						"SELECT s.IsBookingClosed FROM dbo.ExamSchedule s WITH (UPDLOCK, HOLDLOCK) " +
						"JOIN dbo.ExamScheduleLocation l ON l.ExamScheduleId = s.Id WHERE l.Id = @p0", group.Key).ToList();
					if (closed.Count == 0 || closed[0])
						return 8;

					// Serialize bookings for this schedule and location until the insert commits.
					var locked = db.Database.SqlQuery<int>(
						"SELECT Id FROM dbo.ExamScheduleLocation WITH (UPDLOCK, HOLDLOCK) WHERE Id = @p0", group.Key).ToList();
					if (locked.Count == 0)
						return 7;

					var quota = db.ExamScheduleLocations.Where(x => x.Id == group.Key)
						.Select(x => x.Location.Quota).FirstOrDefault();
					if (!quota.HasValue)
						continue;

					int taken = db.ExamScheduleRegistrationDetails.Count(x => x.ExamScheduleLocationId == group.Key
						&& (!x.ExamScheduleVerifications.Any() || x.ExamScheduleVerifications
							.OrderByDescending(v => v.Date).ThenByDescending(v => v.Id)
							.Select(v => (int?)v.Approved).FirstOrDefault() != -1));
					if (taken + group.Count() > quota.Value)
						return 7;
				}

				db.ExamScheduleRegistrations.Add(registration);
				db.SaveChanges();
				transaction.Commit();
				return 0;
			}
		}

		public async Task<int> CreateHandler(CreatePostViewModel data, Member member, int isPayment, bool enforceLocationQuota = false)
		{
			if ((from x in data.Ids
				 where x.Value
				 select x.Key into x
				 where examScheduleRepository.GetLocations((ExamScheduleLocation y) => y.Id == x).FirstOrDefault().ExamSchedule.Course.Certification.Requirement == 1
				 select x).Count() > 0 && (member.ExpiredDate == null || member.ExpiredDate == "" || DateTime.ParseExact(member.ExpiredDate, "yyyyMMdd", null) < DateTime.Now.Date))
			{
				return 6;
			}
			string memberId = member.Id;
			DateTime current = DateTime.Now;
			data.Ids = data.Ids.Where((KeyValuePair<int, bool> x) => x.Value).ToDictionary((KeyValuePair<int, bool> x) => x.Key, (KeyValuePair<int, bool> x) => x.Value);
			foreach (KeyValuePair<int, bool> item in data.Ids)
			{
				ExamScheduleLocation loc = examScheduleRepository.GetLocations((ExamScheduleLocation x) => x.Id == item.Key).FirstOrDefault();
				List<ExamScheduleLocation> source = (from x in examScheduleRepository.GetLocations((ExamScheduleLocation x) => x.Id != item.Key && x.ExamSchedule.CourseId == loc.ExamSchedule.CourseId)
													 where data.Ids.ContainsKey(x.Id)
													 select x).ToList();
				if (source.Count() > 0)
				{
					return 3;
				}
				List<ExamScheduleLocation> source2 = (from x in examScheduleRepository.GetLocations((ExamScheduleLocation x) => x.Id != item.Key && x.ExamSchedule.ExamDate == loc.ExamSchedule.ExamDate && ((x.ExamSchedule.StartTime >= loc.ExamSchedule.StartTime && x.ExamSchedule.StartTime <= loc.ExamSchedule.EndTime) || (x.ExamSchedule.EndTime >= loc.ExamSchedule.StartTime && x.ExamSchedule.EndTime <= loc.ExamSchedule.EndTime) || (loc.ExamSchedule.StartTime >= x.ExamSchedule.StartTime && loc.ExamSchedule.StartTime <= x.ExamSchedule.EndTime) || (loc.ExamSchedule.EndTime >= x.ExamSchedule.StartTime && loc.ExamSchedule.EndTime <= x.ExamSchedule.EndTime)))
													  where data.Ids.ContainsKey(x.Id)
													  select x).ToList();
				List<ExamScheduleLocation> source3 = (from x in examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleRegistration.MemberId == memberId)
													  select x.ExamScheduleLocation into x
													  where x.ExamSchedule.ExamDate == loc.ExamSchedule.ExamDate && ((x.ExamSchedule.StartTime >= loc.ExamSchedule.StartTime && x.ExamSchedule.StartTime <= loc.ExamSchedule.EndTime) || (x.ExamSchedule.EndTime >= loc.ExamSchedule.StartTime && x.ExamSchedule.EndTime <= loc.ExamSchedule.EndTime) || (loc.ExamSchedule.StartTime >= x.ExamSchedule.StartTime && loc.ExamSchedule.StartTime <= x.ExamSchedule.EndTime) || (loc.ExamSchedule.EndTime >= x.ExamSchedule.StartTime && loc.ExamSchedule.EndTime <= x.ExamSchedule.EndTime))
													  select x).ToList();
				if (source2.Count() > 0 || source3.Count() > 0)
				{
					return 1;
				}
				List<ExamScheduleLocation> source4 = (from x in examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleRegistration.MemberId == memberId)
													  where x.ExamScheduleVerifications.LastOrDefault() == null || x.ExamScheduleVerifications.LastOrDefault().Approved == 1
													  select x.ExamScheduleLocation into x
													  where x.ExamSchedule.CourseId == loc.ExamSchedule.CourseId && x.ExamSchedule.ExamDate.Add(x.ExamSchedule.EndTime) > current
													  select x).ToList();
				if (source4.Count() > 0)
				{
					return 2;
				}
				if (loc.ExamSchedule.Users.Select((User x) => x.EmailIAI).Contains(memberId))
				{
					return 4;
				}
				if ((from x in loc.ExamSchedule.ExamScheduleLocations.SelectMany((ExamScheduleLocation x) => x.ExamScheduleLocationInvigilators)
					 where x.User.EmailIAI == memberId
					 select x).Count() > 0)
				{
					return 5;
				}
			}
			List<ExamScheduleRegistrationDetail> list = new List<ExamScheduleRegistrationDetail>();
			foreach (KeyValuePair<int, bool> item2 in data.Ids.Where((KeyValuePair<int, bool> x) => x.Value))
			{
				list.Add(new ExamScheduleRegistrationDetail
				{
					ExamScheduleLocationId = item2.Key
				});
			}
			ExamScheduleRegistration examScheduleRegistration = new ExamScheduleRegistration
			{
				MemberId = memberId,
				MembershipTypeId = data.MembershipType,
				Date = current,
				Agreed = (data.Agreement ? 1 : (-1)),
				ExamScheduleRegistrationDetails = list
			};
			if (enforceLocationQuota)
			{
				int quotaResult = SaveWithLocationQuota(examScheduleRegistration);
				if (quotaResult != 0)
					return quotaResult;
			}
			else
			{
				examScheduleRegistrationRepository.Add(examScheduleRegistration);
			}
			decimal amount = default(decimal);
			DetailViewModel temp = new DetailViewModel();
			foreach (ExamScheduleRegistrationDetail examScheduleRegistrationDetail in examScheduleRegistration.ExamScheduleRegistrationDetails)
			{
				amount += (decimal)((!temp.IsPacket(memberId, temp.GetExamScheduleLocation(examScheduleRegistrationDetail.ExamScheduleLocationId).ExamSchedule.Course.CertificationId, data.MembershipType, temp.GetExamScheduleLocation(examScheduleRegistrationDetail.ExamScheduleLocationId).ExamSchedule.CourseId, examScheduleRegistration.Id)) ? temp.GetPrice(data.MembershipType, temp.GetExamScheduleLocation(examScheduleRegistrationDetail.ExamScheduleLocationId).ExamSchedule.CourseId, memberId, examScheduleRegistration.Id) : 0);
			}
			amount = (temp.IsPacket(memberId, temp.GetExamScheduleLocation(examScheduleRegistration.ExamScheduleRegistrationDetails.FirstOrDefault().ExamScheduleLocationId).ExamSchedule.Course.CertificationId, data.MembershipType, 0, examScheduleRegistration.Id) ? (temp.GetPacketPrice(temp.GetExamScheduleLocation(examScheduleRegistration.ExamScheduleRegistrationDetails.FirstOrDefault().ExamScheduleLocationId).ExamSchedule.Course.CertificationId, data.MembershipType, memberId, examScheduleRegistration.Id) + amount) : amount);
			base.Session[Key.REGISTERED_SCHEDULE] = examScheduleRegistration;
			string kode = "";
			int examScheduleLocationId = list.FirstOrDefault().ExamScheduleLocationId;
			ExamScheduleLocation examScheduleLocation = examScheduleRepository.GetLocations((ExamScheduleLocation x) => x.Id == examScheduleLocationId).FirstOrDefault();
			List<CertificationMember> members = certificationRepository.GetMembers((CertificationMember x) => x.MemberId == memberId && x.CertificationId == examScheduleLocation.ExamSchedule.Course.CertificationId);
			if (members.Count() <= 0)
			{
				CertificationMember certificationMember2 = new CertificationMember
				{
					CertificationId = examScheduleLocation.ExamSchedule.Course.CertificationId,
					Date = current,
					MemberId = memberId
				};
				kode = ((from x in certificationRepository.GetMembers((CertificationMember x) => x.CertificationId == examScheduleLocation.ExamSchedule.Course.CertificationId)
						 orderby x.Date
						 select x).LastOrDefault() ?? new CertificationMember
						 {
							 ExamMemberId = "0/0/0"
						 }).ExamMemberId;
				certificationMember2.ExamMemberId = certificationRepository.Find(certificationMember2.CertificationId).Code + "/" + current.Year + "/" + (int.Parse(kode.Split('/')[2]) + 1);
				kode = certificationMember2.ExamMemberId;
				certificationRepository.AddMember(certificationMember2);
				int num = 0;
				while (true)
				{
					if (num < 5 && certificationRepository.GetMembers((CertificationMember x) => x.ExamMemberId == kode && x.Id < certificationMember2.Id).Count() > 0)
					{
						kode = ((from x in certificationRepository.GetMembers((CertificationMember x) => x.CertificationId == examScheduleLocation.ExamSchedule.Course.CertificationId)
								 orderby x.Date
								 select x).LastOrDefault() ?? new CertificationMember
								 {
									 ExamMemberId = "0/0/0"
								 }).ExamMemberId;
						certificationMember2.ExamMemberId = certificationRepository.Find(certificationMember2.CertificationId).Code + "/" + current.Year + "/" + (int.Parse(kode.Split('/')[2]) + 1);
						kode = certificationMember2.ExamMemberId;
						certificationRepository.UpdateMember(certificationMember2);
						num++;
						continue;
					}
					break;
				}
			}
			else
			{
				int certificationId = examScheduleLocation.ExamSchedule.Course.CertificationId;
				CertificationMember certificationMember3 = certificationRepository.GetMembers((CertificationMember x) => x.MemberId == memberId && x.CertificationId == certificationId).LastOrDefault();
				kode = certificationMember3.ExamMemberId;
				if (certificationMember3.Date.AddYears(examScheduleLocation.ExamSchedule.Course.Certification.Duration).Date < DateTime.Now.Date)
				{
					CertificationMember certificationMember = new CertificationMember
					{
						CertificationId = examScheduleLocation.ExamSchedule.Course.CertificationId,
						Date = current,
						MemberId = memberId
					};
					kode = ((from x in certificationRepository.GetMembers((CertificationMember x) => x.CertificationId == examScheduleLocation.ExamSchedule.Course.CertificationId)
							 orderby x.Date
							 select x).LastOrDefault() ?? new CertificationMember
							 {
								 ExamMemberId = "0/0/0"
							 }).ExamMemberId;
					certificationMember.ExamMemberId = certificationRepository.Find(certificationMember.CertificationId).Code + "/" + current.Year + "/" + (int.Parse(kode.Split('/')[2]) + 1);
					kode = certificationMember.ExamMemberId;
					certificationRepository.AddMember(certificationMember);
					int num2 = 0;
					while (true)
					{
						if (num2 >= 5 || certificationRepository.GetMembers((CertificationMember x) => x.ExamMemberId == kode && x.Id < certificationMember.Id).Count() <= 0)
						{
							break;
						}
						kode = ((from x in certificationRepository.GetMembers((CertificationMember x) => x.CertificationId == examScheduleLocation.ExamSchedule.Course.CertificationId)
								 orderby x.Date
								 select x).LastOrDefault() ?? new CertificationMember
								 {
									 ExamMemberId = "0/0/0"
								 }).ExamMemberId;
						certificationMember.ExamMemberId = certificationRepository.Find(certificationMember.CertificationId).Code + "/" + current.Year + "/" + (int.Parse(kode.Split('/')[2]) + 1);
						kode = certificationMember.ExamMemberId;
						certificationRepository.UpdateMember(certificationMember);
						num2++;
					}
				}
			}
			Member member2 = await memberWebService.GetMember(base.Request, memberId);
			if (isPayment == 1 && amount > 0m)
			{
				await paymentWebService.AddPayment(base.Request, examScheduleRegistrationRepository.Find(examScheduleRegistration.Id), amount, member2, kode);
			}
			if (amount > 0m && temp.IsPacket(memberId, temp.GetExamScheduleLocation(examScheduleRegistration.ExamScheduleRegistrationDetails.FirstOrDefault().ExamScheduleLocationId).ExamSchedule.Course.CertificationId, data.MembershipType, 0, examScheduleRegistration.Id))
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
			if (base.ModelState.IsValid)
			{
				switch (await CreateHandler(data, Member(), 1))
				{
					case 1:
						return ResponseJson("error", "Jadwal ujian yang dipilih berbenturan");
					case 2:
						return ResponseJson("error", "Anda sudah memiliki jadwal ujian mendatang dengan subjek ujian yang sama");
					case 3:
						return ResponseJson("error", "Anda tidak bisa mendaftar lebih dari 1 jadwal untuk subjek ujian yang sama");
					case 4:
						return ResponseJson("error", "Anda tidak bisa mendaftar karena anda terdaftar sebagai korektor ujian yang didaftarkan");
					case 5:
						return ResponseJson("error", "Anda tidak bisa mendaftar karena anda terdaftar sebagai pengawas ujian yang didaftarkan");
					case 6:
						return ResponseJson("error", "Anda tidak bisa mendaftar karena anda bukan merupakan anggota aktif");
				}
			}
			return ResponseJson("successAndRedirect", "Registrasi ujian telah disimpan", base.Url.Action("Detail"));
		}

		[AuthorizeUser(Type = "Member")]
		public async Task<ActionResult> Detail()
		{
			if (base.Session[Key.REGISTERED_SCHEDULE] == null)
			{
				return RedirectToAction("Create");
			}
			DetailViewModel detailViewModel = new DetailViewModel
			{
				Registration = examScheduleRegistrationRepository.Find(((ExamScheduleRegistration)base.Session[Key.REGISTERED_SCHEDULE]).Id),
				Member = Member()
			};
			DetailViewModel detailViewModel2 = detailViewModel;
			detailViewModel2.Regions = await regionRepository.Get(base.Request);
			detailViewModel.Request = base.Request;
			DetailViewModel data = detailViewModel;
			int examScheduleLocationId = data.Registration.ExamScheduleRegistrationDetails.FirstOrDefault().ExamScheduleLocationId;
			ExamScheduleLocation loc = examScheduleRepository.GetLocations((ExamScheduleLocation x) => x.Id == examScheduleLocationId).FirstOrDefault();
			string memberId = Member().Id;
			data.ExamMemberId = certificationRepository.GetMembers((CertificationMember x) => x.MemberId == memberId && x.CertificationId == loc.ExamSchedule.Course.CertificationId).LastOrDefault().ExamMemberId;
			await data.GetPaymentStatus(data.Registration.ExamScheduleRegistrationDetails.ToList());
			return View(data);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Member")]
		public async Task<ActionResult> Previewed(int id, int periodId)
		{
			Member member = await memberWebService.GetMember(base.Request, Member().EmailIAI);
			DateTime now = DateTime.Now.Date;
			string memberId = Member().Id;
			IndexViewModel indexViewModel = new IndexViewModel();
			indexViewModel.ExamScheduleRegistrations = (from x in examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleRegistration.MemberId == memberId && x.ExamScheduleLocation.ExamSchedule.ExamDate >= now && x.ExamScheduleLocation.ExamSchedule.Course.CertificationId == id && x.ExamScheduleLocation.ExamSchedule.PeriodId == periodId)
														where GetVerified(x.Id) == 1
														select x).ToList();
			indexViewModel.Member = member;
			indexViewModel.Request = base.Request;
			IndexViewModel indexViewModel2 = indexViewModel;
			base.Session[Key.PREVIEWED_DATA] = indexViewModel2;
			if (indexViewModel2.ExamScheduleRegistrations.Count() > 0)
			{
				return ResponseJson("redirect", base.Url.Action("Previewed"));
			}
			if (examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleRegistration.MemberId == memberId && x.ExamScheduleLocation.ExamSchedule.ExamDate >= now && x.ExamScheduleLocation.ExamSchedule.Course.CertificationId == id && x.ExamScheduleLocation.ExamSchedule.PeriodId == periodId).Count() <= 0)
			{
				return ResponseJson("error", "Anda tidak memiliki jadwal ujian yang akan datang");
			}
			return ResponseJson("error", "Anda tidak memiliki jadwal ujian yang sudah diterima");
		}

		[AuthorizeUser(Type = "Member")]
		public int GetVerified(int id)
		{
			List<ExamScheduleVerification> source = (from x in examScheduleRegistrationRepository.GetVerifications((ExamScheduleVerification x) => x.ExamScheduleRegistrationDetails.Where((ExamScheduleRegistrationDetail y) => y.Id == id).Count() > 0)
													 orderby x.Date descending
													 select x).ToList();
			if (source.Count() != 0)
			{
				return source.FirstOrDefault().Approved;
			}
			return 0;
		}

		[AuthorizeUser(Type = "Member")]
		public ActionResult Previewed()
		{
			IndexViewModel indexViewModel = (IndexViewModel)base.Session[Key.PREVIEWED_DATA];
			base.Session[Key.MEMBER] = indexViewModel.Member;
			base.Session[Key.MEMBER_NAME] = indexViewModel.Member.Name;
			base.Session[Key.MEMBER_PHOTO] = indexViewModel.Member.Photo;
			string image = indexViewModel.ExamScheduleRegistrations.FirstOrDefault().ExamScheduleLocation.ExamSchedule.Course.Certification.Image;
			base.Session["Certification Image"] = ((image == null || image == "") ? "/Content/Images/ikatan-akuntansi-indonesia.png" : ("/Files/" + image));
			return View(indexViewModel);
		}

		public ActionResult Payment(string id)
		{
			PaymentViewModel model = new PaymentViewModel
			{
				Data = paymentWebService.OpenPayment(id)
			};
			return View(model);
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
				Request = Request
			};
			SearchRegistrationViewModel temp;
			if ((temp = (SearchRegistrationViewModel)base.Session[Key.SEARCH_REGISTRATION]) != null)
			{
				var db = DatabaseRepository.GetInstance();
				var query = db.ExamScheduleRegistrationDetails
					.Include(x => x.ExamScheduleRegistration.MembershipType)
					.Include(x => x.ExamScheduleLocation.Location)
					.Include(x => x.ExamScheduleLocation.ExamSchedule.Course.Certification)
					.Include(x => x.ExamScheduleVerifications.Select(y => y.User))
					.AsQueryable()
					.Where(x =>
					(temp.CertificationId == 0 || x.ExamScheduleLocation.ExamSchedule.Course.CertificationId == temp.CertificationId)
					&& (temp.PeriodId == 0 || x.ExamScheduleLocation.ExamSchedule.PeriodId == temp.PeriodId)
					&& (temp.StatusId == 0 || (temp.StatusId == -2
						? x.ExamScheduleVerifications.Count() == 0
						: x.ExamScheduleVerifications.OrderByDescending(y => y.Date).FirstOrDefault().Approved == temp.StatusId))
					&& (temp.CourseId == 0 || x.ExamScheduleLocation.ExamSchedule.CourseId == temp.CourseId));

				if (temp.ExamDate.HasValue)
				{
					DateTime dateStart = temp.ExamDate.Value.Date;
					DateTime dateEnd = dateStart.AddDays(1);
					query = query.Where(x => x.ExamScheduleLocation.ExamSchedule.ExamDate >= dateStart
						&& x.ExamScheduleLocation.ExamSchedule.ExamDate < dateEnd);
				}

				if (temp.StartTime.HasValue)
				{
					TimeSpan startTime = temp.StartTime.Value;
					TimeSpan endTime = startTime.Add(TimeSpan.FromMinutes(1));
					query = query.Where(x => x.ExamScheduleLocation.ExamSchedule.StartTime >= startTime
						&& x.ExamScheduleLocation.ExamSchedule.StartTime < endTime);
				}

				string keyword = (temp.Keyword ?? String.Empty).Trim().ToLowerInvariant();
				if (keyword.Length > 0)
				{
					List<string> matchingMemberIds = new List<string>();
					try
					{
						string pattern = "%" + keyword + "%";
						matchingMemberIds = DatabaseRepository.GetInstance().Database.SqlQuery<string>(@"
							SELECT EmailIAI
							FROM [iai_membership].[dbo].[trAnggota]
							WHERE LOWER(ISNULL(CAST(NamaLengkap AS NVARCHAR(4000)), N'')) LIKE @pattern
								OR LOWER(ISNULL(CAST(EmailIAI AS NVARCHAR(4000)), N'')) LIKE @pattern
								OR LOWER(ISNULL(CAST(NomorAnggota AS NVARCHAR(4000)), N'')) LIKE @pattern",
							new SqlParameter("@pattern", pattern)).ToList();
					}
					catch (Exception)
					{
						// Keep searching by email and exam number if the membership lookup is unavailable.
					}

					matchingMemberIds.AddRange(db.CertificationMembers.AsNoTracking()
						.Where(x => x.ExamMemberId != null && x.ExamMemberId.ToLower().Contains(keyword))
						.Select(x => x.MemberId)
						.ToList());
					var normalizedMemberIds = matchingMemberIds
						.Where(x => !String.IsNullOrWhiteSpace(x))
						.Select(x => x.Trim().ToLowerInvariant())
						.Distinct()
						.ToList();
					query = query.Where(x => x.ExamScheduleRegistration.MemberId.ToLower().Contains(keyword)
						|| normalizedMemberIds.Contains(x.ExamScheduleRegistration.MemberId.ToLower()));
				}

				data.ExamScheduleRegistrations = query
					.OrderBy(x => x.ExamScheduleLocation.ExamSchedule.ExamDate)
					.ThenBy(x => x.ExamScheduleLocation.ExamSchedule.StartTime)
					.ToList();
				var memberIds = data.ExamScheduleRegistrations.Select(x => x.ExamScheduleRegistration.MemberId).Distinct().ToList();
				var certificationIds = data.ExamScheduleRegistrations.Select(x => x.ExamScheduleLocation.ExamSchedule.Course.CertificationId).Distinct().ToList();
				data.CertificationMemberLookup = new List<CertificationMember>();
				foreach (var memberIdBatch in memberIds.Select((value, index) => new { value, index }).GroupBy(x => x.index / 900))
				{
					var batch = memberIdBatch.Select(x => x.value).ToList();
					data.CertificationMemberLookup.AddRange(certificationRepository.GetMembers(x => batch.Contains(x.MemberId) && certificationIds.Contains(x.CertificationId)));
				}
				if (memberIds.Count <= 1000 && certificationIds.Count <= 1000)
					data.PreloadPageData(data.ExamScheduleRegistrations);

				TempData["Certification"] = temp.CertificationId;
				TempData["Course"] = temp.CourseId;
				TempData["Period"] = temp.PeriodId;
				TempData["Status"] = temp.StatusId;
				TempData["Keyword"] = temp.Keyword;
				TempData["ExamDate"] = temp.ExamDate;
				TempData["StartTime"] = temp.StartTime;

				await data.GetPaymentStatus(data.ExamScheduleRegistrations);

				var memberRows = new List<MembershipMemberRow>();
				foreach (var memberIdBatch in memberIds.Select((value, index) => new { value, index }).GroupBy(x => x.index / 900))
				{
					var batch = memberIdBatch.Select(x => x.value).ToList();
					var parameters = batch.Select((email, index) => new SqlParameter("@email" + index, email)).ToArray();
					string parameterNames = String.Join(",", parameters.Select(x => x.ParameterName));
					try
					{
						memberRows.AddRange(db.Database.SqlQuery<MembershipMemberRow>(
							"SELECT EmailIAI, NomorAnggota AS MemberId, NamaLengkap AS Name FROM [iai_membership].[dbo].[trAnggota] WHERE EmailIAI IN (" + parameterNames + ")",
							parameters).ToList());
					}
					catch (Exception)
					{
						// Fall back to the member service for addresses not found in the membership database.
					}
				}
				var knownEmails = new HashSet<string>(memberRows.Select(x => x.EmailIAI), StringComparer.OrdinalIgnoreCase);
			var missingEmails = memberIds.Where(x => !knownEmails.Contains(x)).ToList();
			var fallbackMembers = await Task.WhenAll(missingEmails.Select(async email =>
			{
				try
				{
					Member member = await data.GetMemberIn(email);
					return new MembershipMemberRow { EmailIAI = email, MemberId = member.MemberId, Name = member.Name };
				}
				catch (Exception)
				{
					return new MembershipMemberRow { EmailIAI = email, MemberId = email, Name = String.Empty };
				}
			}));
			memberRows.AddRange(fallbackMembers);
			data.Members = memberRows.Select(x => new Member
			{
				Id = x.EmailIAI,
				EmailIAI = x.EmailIAI,
				MemberId = x.MemberId,
				Name = x.Name
			}).ToList();
			}
			return View(data);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public async Task<ActionResult> VerificationData()
		{
			int draw, start, length;
			Int32.TryParse(Request.Form["draw"], out draw);
			Int32.TryParse(Request.Form["start"], out start);
			Int32.TryParse(Request.Form["length"], out length);
			start = Math.Max(0, start);
			length = Math.Max(1, Math.Min(100, length == 0 ? 10 : length));

			var db = DatabaseRepository.GetInstance();
			var allRegistrations = db.ExamScheduleRegistrationDetails.AsNoTracking();
			var query = allRegistrations.AsQueryable();
			var filters = base.Session[Key.SEARCH_REGISTRATION] as SearchRegistrationViewModel;
			if (filters != null)
			{
				string keyword = (filters.Keyword ?? String.Empty).Trim().ToLower();
				if (keyword.Length > 0)
				{
					List<string> matchingMemberIds;
					try
					{
						string pattern = "%" + keyword + "%";
						matchingMemberIds = db.Database.SqlQuery<string>(@"
							SELECT EmailIAI
							FROM [iai_membership].[dbo].[trAnggota]
							WHERE LOWER(ISNULL(CAST(NamaLengkap AS NVARCHAR(4000)), N'')) LIKE @pattern
								OR LOWER(ISNULL(CAST(EmailIAI AS NVARCHAR(4000)), N'')) LIKE @pattern
								OR LOWER(ISNULL(CAST(NomorAnggota AS NVARCHAR(4000)), N'')) LIKE @pattern",
							new SqlParameter("@pattern", pattern)).ToList();
					}
					catch (Exception)
					{
						matchingMemberIds = new List<string>();
					}
					matchingMemberIds.AddRange(db.CertificationMembers.AsNoTracking()
						.Where(x => x.ExamMemberId != null && x.ExamMemberId.ToLower().Contains(keyword))
						.Select(x => x.MemberId)
						.ToList());
					matchingMemberIds = matchingMemberIds
						.Where(x => !String.IsNullOrWhiteSpace(x))
						.Select(x => x.Trim().ToLowerInvariant())
						.Distinct()
						.ToList();

					query = query.Where(x => x.ExamScheduleRegistration.MemberId.ToLower().Contains(keyword)
						|| matchingMemberIds.Contains(x.ExamScheduleRegistration.MemberId.ToLower()));
				}

				query = query.Where(x => (filters.CertificationId == 0 || x.ExamScheduleLocation.ExamSchedule.Course.CertificationId == filters.CertificationId)
					&& (filters.PeriodId == 0 || x.ExamScheduleLocation.ExamSchedule.PeriodId == filters.PeriodId)
					&& (filters.StatusId == 0 || (filters.StatusId == -2
						? !x.ExamScheduleVerifications.Any()
						: x.ExamScheduleVerifications.OrderByDescending(y => y.Date).Select(y => (int?)y.Approved).FirstOrDefault() == filters.StatusId))
					&& (filters.CourseId == 0 || x.ExamScheduleLocation.ExamSchedule.CourseId == filters.CourseId));

				if (filters.StartTime.HasValue)
				{
					TimeSpan startTime = filters.StartTime.Value;
					TimeSpan endTime = startTime.Add(TimeSpan.FromMinutes(1));
					query = query.Where(x => x.ExamScheduleLocation.ExamSchedule.StartTime >= startTime
						&& x.ExamScheduleLocation.ExamSchedule.StartTime < endTime);
				}

				if (filters.ExamDate.HasValue)
				{
					DateTime examDateStart = filters.ExamDate.Value.Date;
					DateTime examDateEnd = examDateStart.AddDays(1);
					query = query.Where(x => x.ExamScheduleLocation.ExamSchedule.ExamDate >= examDateStart
						&& x.ExamScheduleLocation.ExamSchedule.ExamDate < examDateEnd);
				}
			}

			int recordsTotal = allRegistrations.Count();
			int recordsFiltered = query.Count();
			bool descending = String.Equals(Request.Form["order[0][dir]"], "desc", StringComparison.OrdinalIgnoreCase);
			switch (Request.Form["order[0][column]"])
			{
				case "4": query = descending ? query.OrderByDescending(x => x.ExamScheduleLocation.ExamSchedule.Course.Certification.Name) : query.OrderBy(x => x.ExamScheduleLocation.ExamSchedule.Course.Certification.Name); break;
				case "5": query = descending ? query.OrderByDescending(x => x.ExamScheduleLocation.ExamSchedule.Course.Name) : query.OrderBy(x => x.ExamScheduleLocation.ExamSchedule.Course.Name); break;
				case "7": query = descending ? query.OrderByDescending(x => x.ExamScheduleRegistration.MembershipType.Name) : query.OrderBy(x => x.ExamScheduleRegistration.MembershipType.Name); break;
				case "8": query = descending ? query.OrderByDescending(x => x.ExamScheduleLocation.ExamSchedule.ExamDate).ThenByDescending(x => x.ExamScheduleLocation.ExamSchedule.StartTime) : query.OrderBy(x => x.ExamScheduleLocation.ExamSchedule.ExamDate).ThenBy(x => x.ExamScheduleLocation.ExamSchedule.StartTime); break;
				case "12": query = descending ? query.OrderByDescending(x => x.ExamScheduleRegistration.Date) : query.OrderBy(x => x.ExamScheduleRegistration.Date); break;
				case "13": query = descending ? query.OrderByDescending(x => x.ExamScheduleVerifications.OrderByDescending(v => v.Date).Select(v => (DateTime?)v.Date).FirstOrDefault()) : query.OrderBy(x => x.ExamScheduleVerifications.OrderByDescending(v => v.Date).Select(v => (DateTime?)v.Date).FirstOrDefault()); break;
				default: query = query.OrderBy(x => x.Id); break;
			}

			var registrations = query
				.Include(x => x.ExamScheduleRegistration.MembershipType)
				.Include(x => x.ExamScheduleLocation.ExamSchedule.Course.Certification)
				.Include(x => x.ExamScheduleVerifications.Select(v => v.User))
				.Skip(start).Take(length).ToList();
			var model = new VerificationViewModel { Request = Request, ExamScheduleRegistrations = registrations };
			model.PreloadPageData(registrations);
			var memberIds = registrations.Select(x => x.ExamScheduleRegistration.MemberId).Distinct().ToList();
			var certificationIds = registrations.Select(x => x.ExamScheduleLocation.ExamSchedule.Course.CertificationId).Distinct().ToList();
			model.CertificationMemberLookup = certificationRepository.GetMembers(x => memberIds.Contains(x.MemberId) && certificationIds.Contains(x.CertificationId));

			if (memberIds.Count > 0)
			{
				var memberParameters = memberIds.Select((email, index) => new SqlParameter("@email" + index, email)).ToArray();
				string memberParameterNames = String.Join(",", memberParameters.Select(x => x.ParameterName));
				string memberSql = "SELECT EmailIAI, NomorAnggota AS MemberId, NamaLengkap AS Name FROM [iai_membership].[dbo].[trAnggota] WHERE EmailIAI IN (" + memberParameterNames + ")";
				List<MembershipMemberRow> memberRows;
				try
				{
					memberRows = db.Database.SqlQuery<MembershipMemberRow>(memberSql, memberParameters).ToList();
				}
				catch (Exception)
				{
					memberRows = new List<MembershipMemberRow>();
				}
				var knownMemberIds = new HashSet<string>(memberRows.Select(x => x.EmailIAI), StringComparer.OrdinalIgnoreCase);
				var missingMemberIds = memberIds.Where(x => !knownMemberIds.Contains(x)).ToList();
				if (missingMemberIds.Count > 0)
				{
					var fallbackRows = await Task.WhenAll(missingMemberIds.Select(async email =>
					{
						try
						{
							Member member = await new MemberWebService().GetMember(Request, email);
							return new MembershipMemberRow { EmailIAI = email, MemberId = member.MemberId, Name = member.Name };
						}
						catch (Exception)
						{
							return new MembershipMemberRow { EmailIAI = email, MemberId = email, Name = string.Empty };
						}
					}));
					memberRows.AddRange(fallbackRows);
				}
				model.Members = memberRows.Select(x => new Member
				{
					Id = x.EmailIAI,
					EmailIAI = x.EmailIAI,
					MemberId = x.MemberId,
					Name = x.Name
				}).ToList();

				model.paymentStatuses = new List<PaymentStatus>();
			}
			else
			{
				model.Members = new List<Member>();
				model.paymentStatuses = new List<PaymentStatus>();
			}

			var rows = registrations.Select(item =>
			{
				string email = item.ExamScheduleRegistration.MemberId;
				int courseId = item.ExamScheduleLocation.ExamSchedule.CourseId;
				int tried = model.GetTried(item.Id, courseId, email, item.ExamScheduleRegistration);
				var latestVerification = item.ExamScheduleVerifications.OrderByDescending(x => x.Date).FirstOrDefault();
				return new
				{
					id = item.Id,
					examMemberId = model.GetExamMemberId(item),
					memberId = model.GetMember(email).MemberId ?? "",
					memberName = model.GetMember(email).Name ?? "",
					paymentCode = GetVerificationPaymentCode(item, model.CertificationMemberLookup),
					certification = item.ExamScheduleLocation.ExamSchedule.Course.Certification.Name,
					course = item.ExamScheduleLocation.ExamSchedule.Course.Name,
					membershipStatus = model.GetStatus(tried, email),
					membershipType = item.ExamScheduleRegistration.MembershipType.Name,
					examDate = item.ExamScheduleLocation.ExamSchedule.ExamDate.ToString("dd MMMM yyyy") + " " + item.ExamScheduleLocation.ExamSchedule.StartTime.ToTime(),
					documentStatus = model.GetDocumentStatus(item.ExamScheduleLocation.ExamSchedule.Course.CertificationId, email),
					paymentStatus = "",
					verificationStatus = latestVerification == null ? "Belum Diverifikasi" : (latestVerification.Approved == -1 ? "Ditolak" : "Diterima"),
					registrationDate = item.ExamScheduleRegistration.Date.ToString("dd MMMM yyyy"),
					verificationDate = latestVerification == null ? "" : latestVerification.Date.ToString("dd MMMM yyyy"),
					verifier = latestVerification == null ? "" : latestVerification.User.Username,
					description = latestVerification == null ? "" : latestVerification.Description
				};
			}).ToList();
			return Json(new { draw, recordsTotal, recordsFiltered, data = rows });
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public async Task<ActionResult> VerificationPaymentStatus(List<string> codes)
		{
			if (codes == null || codes.Count == 0)
				return Json(new List<PaymentStatus>());
			try
			{
				string paymentIds = String.Join("", codes.Select(x => x + ";"));
				return Json(await paymentWebService.GetPaymentStatus(Request, paymentIds));
			}
			catch (Exception)
			{
				return Json(new List<PaymentStatus>());
			}
		}

		private string GetVerificationPaymentCode(ExamScheduleRegistrationDetail item, List<CertificationMember> certificationMembers)
		{
			int certificationId = item.ExamScheduleLocation.ExamSchedule.Course.CertificationId;
			string memberId = item.ExamScheduleRegistration.MemberId;
			CertificationMember certificationMember = certificationMembers
				.Where(x => x.CertificationId == certificationId && x.MemberId == memberId
					&& item.ExamScheduleRegistration.Date >= x.Date
					&& item.ExamScheduleRegistration.Date <= x.Date.AddYears(x.Certification.Duration))
				.OrderByDescending(x => x.Date).FirstOrDefault();
			string examMemberId = certificationMember == null ? "" : certificationMember.ExamMemberId;
			return (examMemberId ?? "").Split('/')[0] + "-" + item.ExamScheduleRegistration.Date.Month + "/"
				+ item.ExamScheduleRegistration.Date.Year + "/" + item.ExamScheduleRegistration.Id;
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult SearchRegistration(SearchRegistrationViewModel data)
		{
			base.Session[Key.SEARCH_REGISTRATION] = data ?? new SearchRegistrationViewModel();
			return Redirect("/ExamScheduleRegistration/Verification?action=search");
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public async Task<ActionResult> Verification(VerificationPostViewModel data)
		{
			bool isPast = false;
			User u = (User)base.Session[Key.ADMIN];
			ExamScheduleVerification examScheduleVerification = new ExamScheduleVerification
			{
				Approved = data.Status,
				Date = DateTime.Now,
				Description = data.Description,
				UserId = u.Id
			};
			Dictionary<string, List<ExamScheduleRegistrationDetail>> dictionary = new Dictionary<string, List<ExamScheduleRegistrationDetail>>();
			foreach (KeyValuePair<int, bool> item in data.Ids.Where((KeyValuePair<int, bool> x) => x.Value))
			{
				ExamScheduleRegistrationDetail examScheduleRegistrationDetail = examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.Id == item.Key).FirstOrDefault();
				if (examScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.ExamDate.Date.Add(examScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.StartTime) <= DateTime.Now)
				{
					isPast = true;
					continue;
				}
				examScheduleVerification.ExamScheduleRegistrationDetails.Add(examScheduleRegistrationDetail);
				if (dictionary.ContainsKey(examScheduleRegistrationDetail.ExamScheduleRegistration.MemberId))
				{
					dictionary[examScheduleRegistrationDetail.ExamScheduleRegistration.MemberId].Add(examScheduleRegistrationDetail);
					continue;
				}
				List<ExamScheduleRegistrationDetail> list = new List<ExamScheduleRegistrationDetail>();
				list.Add(examScheduleRegistrationDetail);
				dictionary.Add(examScheduleRegistrationDetail.ExamScheduleRegistration.MemberId, list);
			}
			examScheduleRegistrationRepository.AddVerification(examScheduleVerification);
			Email e = emailRepository.Find(1015).Clone();
			string content_ori = e.Content;
			_ = e.Content;
			foreach (KeyValuePair<string, List<ExamScheduleRegistrationDetail>> item2 in dictionary)
			{
				foreach (ExamScheduleRegistrationDetail detail in item2.Value)
				{
					string content10 = content_ori;
					content10 = content10.Replace("{SERTIFIKASI}", detail.ExamScheduleLocation.ExamSchedule.Course.Certification.Name);
					content10 = content10.Replace("{SUBJEKUJIAN}", detail.ExamScheduleLocation.ExamSchedule.Course.Name);
					content10 = content10.Replace("{PERIODE}", detail.ExamScheduleLocation.ExamSchedule.Period.Name);
					content10 = content10.Replace("{TANGGALUJIAN}", detail.ExamScheduleLocation.ExamSchedule.ExamDate.ToString("dd MMMM yyyy"));
					content10 = content10.Replace("{WAKTUMULAI}", detail.ExamScheduleLocation.ExamSchedule.StartTime.ToTime());
					content10 = content10.Replace("{LOKASI}", detail.ExamScheduleLocation.Location.Name);
					content10 = content10.Replace("{NOTES}", examScheduleVerification.Description);
					content10 = content10.Replace("{STATUS}", (examScheduleVerification.Approved == 1) ? "diterima" : "ditolak");
					Member member = await memberWebService.GetMember(base.Request, item2.Key);
					content10 = content10.Replace("{PESERTA}", (member == null) ? item2.Key : member.Name);
					Notification entity = new Notification
					{
						From = ((u.Id == 0) ? u.EmailIAI : u.Id.ToString()),
						To = item2.Key,
						Subject = "Status Penerimaan Ujian",
						SendOn = DateTime.Now,
						Content = content10
					};
					notificationRepository.Add(entity);
					e.Content = content10;
					Attachment attachment = null;
					if (examScheduleVerification.Approved == 1)
					{
						attachment = AttachmentHelper.CreateCalendarEvent(e.Name, detail.ExamScheduleLocation.GetStartDateTime(), detail.ExamScheduleLocation.GetEndDateTime(), detail.ExamScheduleLocation.Location.Name, "Jadwal Ujian");
					}
					SendEmail(item2.Key, e, attachment);
				}
			}
			if (isPast)
			{
				return ResponseJson("successAndRedirect", "Persetujuan registrasi ujian telah disimpan, beberapa gagal karena ujian sudah dimulai", base.Request.UrlReferrer.PathAndQuery);
			}
			return ResponseJson("successAndRedirect", "Persetujuan registrasi ujian telah disimpan", base.Request.UrlReferrer.PathAndQuery);
		}

		[AuthorizeUser(Type = "Admin")]
		public void SendEmail(string to, Email e, Attachment attachment)
		{
			if (to != null && to != "")
			{
				e.Send(to, attachment);
			}
		}

		[AuthorizeUser(Type = "Admin")]
		public int GenerateExamCase(CaseSetting data, List<ExamSchedule> examschedules, int detailId)
		{
			List<ExamCase> list = new List<ExamCase>();
			DateTime date = DateTime.Now.Date;
			DateTime now = DateTime.Now;
			foreach (ExamSchedule item in examschedules)
			{
				List<ExamCase> entities = examCaseRepository.Get((ExamCase x) => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.Id == item.Id && x.ExamScheduleRegistrationDetailId == (int?)detailId).ToList();
				examCaseRepository.Delete(entities);
			}
			Random random = new Random();
			int approve = 1;
			List<Case> collection = (from x in caseRepository.Get((Case x) => x.CaseMakerDetail.CaseMaking.CourseId == data.CourseId && x.CaseReviews.Count() > 0 && x.CaseMakerDetail.CaseMaking.CaseRole.Name.ToLower() == "soal ujian")
									 where x.CaseReviews.OrderBy((CaseReview y) => y.ReviewDate).LastOrDefault().Status == approve
									 where x.EfectiveStartDate.HasValue && x.EfectiveStartDate.Value <= DateTime.Now.Date
									 where !x.EfectiveEndDate.HasValue || (x.EfectiveEndDate.HasValue && x.EfectiveEndDate >= DateTime.Now.Date)
									 where !x.ExpiredDate.HasValue || (x.ExpiredDate.HasValue && x.ExpiredDate >= DateTime.Now.Date)
									 where x.ExamCases.Select((ExamCase y) => y.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule).Distinct().Count() < (x.Duration ?? 0)
									 select x).ToList();
			foreach (ExamSchedule item2 in examschedules.ToList())
			{
				foreach (ExamScheduleRegistrationDetail item3 in (from x in item2.ExamScheduleLocations.SelectMany((ExamScheduleLocation x) => x.ExamScheduleRegistrationDetails)
																  where x.Id == detailId
																  select x).ToList())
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
									ExamScheduleRegistrationDetailId = item3.Id,
									GeneratedAt = now
								});
								list2.Remove(c);
							}
						}
					}
				}
			}
			now = DateTime.Now;
			foreach (ExamCase item4 in list)
			{
				item4.GeneratedAt = now;
			}
			examCaseRepository.Add(list);
			return 0;
		}

		[AuthorizeUser(Type = "Admin")]
		public int GenerateExamCaseNew(CaseSetting data, List<ExamSchedule> examschedules, int detailId)
		{
			List<ExamCase> list = new List<ExamCase>();
			DateTime today = DateTime.Now.Date;
			DateTime todayTime = DateTime.Now;
			List<ExamCase> source = (from x in examCaseRepository.Get((ExamCase x) => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.CourseId == data.CourseId && x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.ExamDate >= today)
									 where x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.ExamDate.Add(x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.StartTime) > todayTime
									 select x).ToList();
			foreach (int? item2 in source.Select((ExamCase x) => x.ExamScheduleRegistrationDetailId).Distinct().ToList())
			{
				List<ExamCase> entities = examCaseRepository.Get((ExamCase x) => x.ExamScheduleRegistrationDetailId == item2);
				examCaseRepository.Delete(entities);
			}
			Random random = new Random();
			int approve = 1;
			List<Case> collection = (from x in caseRepository.Get((Case x) => x.CaseMakerDetail.CaseMaking.CourseId == data.CourseId && x.CaseReviews.Count() > 0 && x.CaseMakerDetail.CaseMaking.CaseRole.Name.ToLower() == "soal ujian")
									 where x.CaseReviews.OrderBy((CaseReview y) => y.ReviewDate).LastOrDefault().Status == approve
									 where x.EfectiveStartDate.HasValue && x.EfectiveStartDate.Value <= DateTime.Now.Date
									 where !x.EfectiveEndDate.HasValue || (x.EfectiveEndDate.HasValue && x.EfectiveEndDate >= DateTime.Now.Date)
									 where !x.ExpiredDate.HasValue || (x.ExpiredDate.HasValue && x.ExpiredDate >= DateTime.Now.Date)
									 where x.ExamCases.Select((ExamCase y) => y.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule).Distinct().Count() < (x.Duration ?? 0)
									 select x).ToList();
			foreach (ExamSchedule item3 in examschedules.ToList())
			{
				List<ExamScheduleRegistrationDetail> list2 = (from x in item3.ExamScheduleLocations.SelectMany((ExamScheduleLocation x) => x.ExamScheduleRegistrationDetails)
															  where x.Id == detailId
															  select x).ToList();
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
			todayTime = DateTime.Now;
			foreach (ExamCase item4 in list)
			{
				item4.GeneratedAt = todayTime;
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

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public async Task<ActionResult> RegisterByAdmin(string data, int locationId)
		{
			string response = "";
			string responseOri = "";
			string[] array = data.Split('\n');
			string[] array2 = array;
			foreach (string member in array2)
			{
				string[] detail = member.Split(',');
				if ((detail.Count() != 3 || detail[0] == null || detail[1] == null || detail[2] == null || detail[0].Trim() == "" || detail[1].Trim() == "" || detail[2].Trim() == "") && (detail.Count() != 5 || detail[0] == null || detail[1] == null || detail[2] == null || detail[3] == null || detail[4] == null || detail[0].Trim() == "" || detail[1].Trim() == "" || detail[2].Trim() == "" || detail[3].Trim() == "" || detail[4].Trim() == ""))
				{
					response = response + member + " --- Terdapat kesalahan format data yang dimasukan</br>";
					responseOri = responseOri + member + "\n";
					continue;
				}
				string memberId = detail[0].Trim();
				Member member2 = await memberWebService.GetMember(base.Request, memberId);
				if (member2.EmailIAI == null || member2.EmailIAI == "")
				{
					response = response + member + " --- Member belum terdaftar di membership</br>";
					responseOri = responseOri + member + "\n";
					continue;
				}
				string temp = detail[1].Trim().ToLower();
				CertificationMembershipType certificationMembershipType = examScheduleRepository.GetLocations((ExamScheduleLocation x) => x.Id == locationId).FirstOrDefault().ExamSchedule.Course.Certification.CertificationMembershipTypes.Where((CertificationMembershipType x) => x.MembershipType.Name.ToLower() == temp).FirstOrDefault();
				if (certificationMembershipType == null)
				{
					response = response + member + " ---- Jenis kepesertaan tidak ditemukan</br>";
					responseOri = responseOri + member + "\n";
					continue;
				}
				if (certificationMembershipType.MembershipType == null)
				{
					response = response + member + " ---- Jenis kepesertaan tidak ditemukan</br>";
					responseOri = responseOri + member + "\n";
					continue;
				}
				int membershipTypeId = certificationMembershipType.MembershipTypeId;
				int isPayment = 0;
				if (!int.TryParse(detail[2].Trim(), out isPayment))
				{
					response = response + member + " --- Terdapat kesalahan format data yang dimasukan</br>";
					responseOri = responseOri + member + "\n";
					continue;
				}
				CreatePostViewModel dataPost = new CreatePostViewModel();
				dataPost.Agreement = true;
				dataPost.Ids = new Dictionary<int, bool>();
				dataPost.Ids.Add(locationId, value: true);
				dataPost.MembershipType = membershipTypeId;
				switch (await CreateHandler(dataPost, await memberWebService.GetMember(base.Request, memberId), isPayment))
				{
					case 1:
						response = response + member + " --- Jadwal ujian yang dipilih berbenturan</br>";
						responseOri = responseOri + member + "\n";
						continue;
					case 2:
						response = response + member + " --- Jadwal ujian yang diregister memiliki subjek ujian yang sama</br>";
						responseOri = responseOri + member + "\n";
						continue;
					case 3:
						response = response + member + " --- Jadwal ujian yang diregister lebih dari 1 untuk subjek ujian yang sama</br>";
						responseOri = responseOri + member + "\n";
						continue;
					case 4:
						response = response + member + " --- Tidak bisa mendaftarkan korektor sebagai peserta</br>";
						responseOri = responseOri + member + "\n";
						continue;
					case 5:
						response = response + member + " --- Tidak bisa mendaftarkan pengawas sebagai peserta</br>";
						responseOri = responseOri + member + "\n";
						continue;
				}
				if (detail.Count() != 5)
				{
					continue;
				}
				int result = 0;
				if (!int.TryParse(detail[3].Trim(), out result))
				{
					response = response + member + " --- Terdapat kesalahan format data yang dimasukan</br>";
					responseOri = responseOri + member + "\n";
					continue;
				}
				if (result < 0 || result > 100)
				{
					response = response + member + " --- Terdapat kesalahan format data yang dimasukan</br>";
					responseOri = responseOri + member + "\n";
					continue;
				}
				int result2 = 0;
				if (!int.TryParse(detail[4].Trim(), out result2))
				{
					response = response + member + " --- Terdapat kesalahan format data yang dimasukan</br>";
					responseOri = responseOri + member + "\n";
					continue;
				}
				if (result2 != 1 && result2 != 0)
				{
					response = response + member + " --- Terdapat kesalahan format data yang dimasukan</br>";
					responseOri = responseOri + member + "\n";
					continue;
				}
				ExamScheduleRegistrationDetail examScheduleRegistrationDetail = examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleRegistration.MemberId == memberId && x.ExamScheduleRegistration.MembershipTypeId == certificationMembershipType.MembershipTypeId && x.ExamScheduleLocationId == locationId).FirstOrDefault();
				ExamScheduleVerification examScheduleVerification = new ExamScheduleVerification
				{
					Approved = 1,
					Date = DateTime.Now,
					Description = "Register By Admin",
					UserId = 21
				};
				examScheduleVerification.ExamScheduleRegistrationDetails.Add(examScheduleRegistrationDetail);
				examScheduleRegistrationRepository.AddVerification(examScheduleVerification);
				ExamResultVerification examResultVerification = new ExamResultVerification
				{
					Approved = 1,
					Date = DateTime.Now,
					UserId = 21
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
					UserId = 21
				};
				yudisium.ExamScheduleRegistrationDetails.Add(examScheduleRegistrationDetail);
				yudisiumRepository.Add(yudisium);
				ExamResult entity = new ExamResult
				{
					ExamScheduleRegistrationDetailId = examScheduleRegistrationDetail.Id,
					IsPass = result2,
					TotalScore = result,
					TransferDate = DateTime.Now
				};
				examResultRepository.Add(entity);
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
			if (c.GroupId.HasValue && cases.Where((ExamCase x) => x.CaseId == c.GroupId).Count() <= 0)
			{
				return GetParent(c.Case2, cases);
			}
			return c;
		}

		[AuthorizeUser(Type = "Member")]
		public ActionResult GetDateByCertification(int id)
		{
			List<string> data = (from x in examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleRegistration.MemberId == Member().Id)
								 where x.ExamScheduleLocation.ExamSchedule.Course.CertificationId == id
								 select x.ExamScheduleLocation.ExamSchedule.ExamDate.ToString("dd MMMM yyyy")).Distinct().ToList();
			return ResponseJson("success", JsonSerialize(data));
		}

		[AuthorizeUser(Type = "Member")]
		public ActionResult GetTimeByCertification(int id)
		{
			List<string> data = (from x in examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleRegistration.MemberId == Member().Id)
								 where x.ExamScheduleLocation.ExamSchedule.Course.CertificationId == id
								 select x.ExamScheduleLocation.ExamSchedule.StartTime.ToString() + " - " + x.ExamScheduleLocation.ExamSchedule.EndTime.ToString()).Distinct().ToList();
			return ResponseJson("success", JsonSerialize(data));
		}

		[AuthorizeUser(Type = "Member")]
		public ActionResult GetDateByPeriod(int id)
		{
			List<string> data = (from x in examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleRegistration.MemberId == Member().Id)
								 where x.ExamScheduleLocation.ExamSchedule.PeriodId == id
								 select x.ExamScheduleLocation.ExamSchedule.ExamDate.ToString("dd MMMM yyyy")).Distinct().ToList();
			return ResponseJson("success", JsonSerialize(data));
		}

		[AuthorizeUser(Type = "Member")]
		public ActionResult GetTimeByPeriod(int id)
		{
			List<string> data = (from x in examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleRegistration.MemberId == Member().Id)
								 where x.ExamScheduleLocation.ExamSchedule.PeriodId == id
								 select x.ExamScheduleLocation.ExamSchedule.StartTime.ToString() + " - " + x.ExamScheduleLocation.ExamSchedule.EndTime.ToString()).Distinct().ToList();
			return ResponseJson("success", JsonSerialize(data));
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult Cancel(int detailId)
		{
			var db = DatabaseRepository.GetInstance();
			using (var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable))
			{
				var locked = db.Database.SqlQuery<int>(
					"SELECT Id FROM dbo.ExamScheduleRegistrationDetail WITH (UPDLOCK, HOLDLOCK) WHERE Id = @p0",
					detailId).ToList();
				if (locked.Count == 0)
					return ResponseJson("error", "Registrasi ujian tidak ditemukan");

				var detail = db.ExamScheduleRegistrationDetails.Single(x => x.Id == detailId);
				if (detail.ExamCorrectors.Any() || detail.ExamResults.Any()
					|| detail.ExamResultVerificationDetails.Any() || detail.Yudisiums.Any()
					|| detail.ExamLogs.Any() || detail.TimeExtensions.Any())
					return ResponseJson("error", "Registrasi ujian tidak dapat dibatalkan karena ujian atau nilai sudah diproses");

				int scheduleId = detail.ExamScheduleLocation.ExamScheduleId;
				var registration = detail.ExamScheduleRegistration;
				bool lastDetail = !db.ExamScheduleRegistrationDetails.Any(x =>
					x.ExamScheduleRegistrationId == detail.ExamScheduleRegistrationId && x.Id != detailId);

				// A verification can be shared by several registrations. Remove only this link.
				foreach (var verification in detail.ExamScheduleVerifications.ToList())
					detail.ExamScheduleVerifications.Remove(verification);

				db.ExamCases.RemoveRange(detail.ExamCases.ToList());
				db.ExamScheduleRegistrationDetails.Remove(detail);
				if (lastDetail)
					db.ExamScheduleRegistrations.Remove(registration);

				db.SaveChanges();
				transaction.Commit();
				return ResponseJson("successAndRedirect", "Registrasi ujian sudah dibatalkan",
					Url.Action("Detail", "ExamSchedule", new { id = scheduleId }));
			}
		}
	}
}
