// IAICertification, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null
// IAICertification.Controllers.ExamController
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Controllers;
using IAICertification.Extensions;
using IAICertification.Helpers;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.Exam;

public class ExamController : BaseController
{
	private CertificationRepository certificationRepository;

	private ExamScheduleRepository examScheduleRepository;

	private CaseSettingRepository caseSettingRepository;

	private UserRepository userRepository;

	private ExamCaseRepository examCaseRepository;

	private ExamLogRepository examLogRepository;

	private ExamScheduleRegistrationRepository examScheduleRegistrationRepository;

	private ExamAnswerRepository examAnswerRepository;

	private RegionRepository regionRepository;

	private LoginExamRepository loginExamRepository;

	private DeviceTransferHistoryRepository deviceTransferHistoryRepository;

	public ExamController()
	{
		certificationRepository = CertificationRepository.GetInstance();
		examScheduleRepository = ExamScheduleRepository.GetInstance();
		caseSettingRepository = CaseSettingRepository.GetInstance();
		userRepository = UserRepository.GetInstance();
		examCaseRepository = ExamCaseRepository.GetInstance();
		examLogRepository = ExamLogRepository.GetInstance();
		examScheduleRegistrationRepository = ExamScheduleRegistrationRepository.GetInstance();
		examAnswerRepository = ExamAnswerRepository.GetInstance();
		regionRepository = RegionRepository.GetInstance();
		loginExamRepository = LoginExamRepository.GetInstance();
		deviceTransferHistoryRepository = DeviceTransferHistoryRepository.GetInstance();
	}

	[AuthorizeUser(Type = "Member")]
	public ActionResult Index()
	{
		return RedirectToAction("Intro");
	}

	[AuthorizeUser(Type = "Member")]
	public ActionResult SebRequired()
	{
		ViewBag.UserAgentDetected = (base.Request.UserAgent ?? string.Empty).IndexOf("SEB", StringComparison.OrdinalIgnoreCase) >= 0;
		ViewBag.ApiVerified = base.Session["SEB_API_VERIFIED"] as bool? == true;
		ViewBag.SebVersion = base.Session["SEB_VERSION"] as string;
		return View();
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Member")]
	public ActionResult ConfirmSeb(bool apiDetected, string version)
	{
		bool userAgentDetected = (base.Request.UserAgent ?? string.Empty).IndexOf("SEB", StringComparison.OrdinalIgnoreCase) >= 0;
		if (apiDetected)
		{
			base.Session["SEB_API_VERIFIED"] = true;
			base.Session["SEB_DETECTED"] = true;
			base.Session["SEB_VERSION"] = string.IsNullOrWhiteSpace(version) ? null : version.Substring(0, Math.Min(version.Length, 200));
		}
		return Json(new { success = apiDetected || userAgentDetected, userAgentDetected, apiDetected, version = base.Session["SEB_VERSION"] as string, environmentStatus = apiDetected ? "SEB_API_AVAILABLE" : (userAgentDetected ? "SEB_USER_AGENT_ONLY" : "NOT_SEB") });
	}

	[AuthorizeUser(Type = "Member")]
	public ActionResult ExitExam()
	{
		Member member = base.Session[Key.MEMBER] as Member;
		LoginExam activeLogin = member == null ? null : loginExamRepository.GetActive(member.Id);
		if (LoginExamRepository.IsTransferPending(activeLogin))
		{
			return new HttpStatusCodeResult(403, "Permintaan pindah device masih menunggu pengawas.");
		}
		if (member != null)
		{
			deviceTransferHistoryRepository.ResolveOpenForMember(member.Id, DateTime.Now);
			foreach (LoginExam login in loginExamRepository.Get(x => x.MemberId == member.Id).ToList())
			{
				if (LoginExamRepository.IsTransferPending(login)) continue;
				loginExamRepository.Delete(login);
			}
		}
		base.Session[Key.MEMBER] = null;
		base.Session[Key.LOGIN_TYPE] = null;
		base.Session[Key.USER_NAME] = null;
		base.Session[Key.USER_PHOTO] = null;
		base.Session["IN EXAM"] = null;
		base.Session["SEB_DETECTED"] = null;
		base.Session["SEB_API_VERIFIED"] = null;
		base.Session.Abandon();
		return Redirect("https://safeexambrowser.org/exit/");
	}

	[AuthorizeUser(Type = "Member")]
	public ActionResult Intro()
	{
		Member member = (Member)base.Session[Key.MEMBER];
		string memberId = member.Id;
		LoginExam activeLogin = loginExamRepository.GetActive(memberId);
		base.Session["ALREADY EXAM"] = null;
		base.Session["DEVICE_TRANSFER_LOGIN_EXAM_ID"] = null;
		if (activeLogin != null && LoginExamRepository.IsTransferPending(activeLogin))
		{
			base.Session["ALREADY EXAM"] = "TRANSFER_PENDING";
			if (string.Equals(activeLogin.TransferSessionToken, base.Session.SessionID, StringComparison.Ordinal) ||
				string.Equals(LoginExamRepository.GetSessionToken(activeLogin.Token), base.Session.SessionID, StringComparison.Ordinal))
				base.Session["DEVICE_TRANSFER_LOGIN_EXAM_ID"] = activeLogin.Id;
			return View();
		}
		if (activeLogin != null && LoginExamRepository.GetSessionToken(activeLogin.Token) != base.Session.SessionID)
		{
			bool isPreviousDeviceAfterApprovedTransfer = LoginExamRepository.IsTransferApproved(activeLogin) &&
				string.Equals(activeLogin.TransferSessionToken, base.Session.SessionID, StringComparison.Ordinal);
			if (!isPreviousDeviceAfterApprovedTransfer &&
				!string.Equals(base.Session["DOUBLE_LOGIN_DETECTED_FOR"] as string, memberId, StringComparison.Ordinal))
			{
				if (deviceTransferHistoryRepository.RecordDetection(activeLogin.Id, memberId, DateTime.Now) == 1)
					base.Session["DOUBLE_LOGIN_DETECTED_FOR"] = memberId;
			}
			base.Session["ALREADY EXAM"] = "ACTIVE_ON_OTHER_DEVICE";
			return View();
		}
		DateTime endRangeDate = DateTime.Now.AddMinutes(15.0);
		TimeSpan now = DateTime.Now.TimeOfDay;
		short status = 4;
		List<ExamScheduleRegistrationDetail> examRegisDetails = (from x in examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleRegistration.MemberId == member.Id && x.ExamScheduleLocation.ExamSchedule.ExamDate == ((DateTime)endRangeDate).Date && x.ExamScheduleLocation.ExamSchedule.StartTime <= ((DateTime)endRangeDate).TimeOfDay && x.ExamLogs.Where((ExamLog y) => y.StatusId == status).Count() <= 0)
																 where x.ExamScheduleLocation.ExamSchedule.GetRealEndTime(member.Id) >= now
																 select x).ToList();
		if (examRegisDetails.Where((ExamScheduleRegistrationDetail x) => x.ExamScheduleVerifications.Count() > 0 && x.ExamScheduleVerifications.LastOrDefault().Approved == 1).Count() <= 0)
		{
			base.Session["IN EXAM"] = null;
			base.Session["ALREADY EXAM"] = null;
			deviceTransferHistoryRepository.ResolveOpenForMember(memberId, DateTime.Now);
			foreach (LoginExam item in loginExamRepository.Get((LoginExam x) => x.MemberId == memberId).ToList())
			{
				loginExamRepository.Delete(item);
			}
			return View();
		}
		base.Session["IN EXAM"] = "EXAM";
		if (activeLogin == null)
		{
			base.Session["ALREADY EXAM"] = null;
			string token = base.Session.SessionID;
			LoginExam loginExam = new LoginExam();
			loginExam.MemberId = member.Id;
			loginExam.Token = token;
			loginExam.Expire = DateTime.Now.AddMinutes(base.Session.Timeout);
			loginExamRepository.Add(loginExam);
		}
		else
		{
			base.Session["ALREADY EXAM"] = null;
			activeLogin.Expire = DateTime.Now.AddMinutes(base.Session.Timeout);
			loginExamRepository.Update(activeLogin);
		}
		ExamScheduleRegistrationDetail examRegisDetail = examRegisDetails.OrderBy((ExamScheduleRegistrationDetail erd) => erd.ExamScheduleLocation.ExamSchedule.StartTime).First();
		int examScheduleId = examRegisDetail.ExamScheduleLocation.ExamScheduleId;
		List<ExamCase> examCases = examCaseRepository.Get((ExamCase x) => x.ExamScheduleRegistrationDetailId == (int?)examRegisDetail.Id).ToList();
		ExamCase tempExamCase = examCases.FirstOrDefault();
		IntroViewModel introViewModel = new IntroViewModel();
		introViewModel.cases = (from x in caseSettingRepository.Get((CaseSetting x) => x.CourseId == examRegisDetail.ExamScheduleLocation.ExamSchedule.CourseId)
								where (x.ValidTo.HasValue && tempExamCase != null && x.ValidTo > tempExamCase.GeneratedAt) || !x.ValidTo.HasValue
								orderby x.Id
								select x).FirstOrDefault().CaseSettingDetails.ToDictionary((CaseSettingDetail x) => x.CaseType.Name, (CaseSettingDetail x) => x.CaseSettingDetailDifficulties.Sum((CaseSettingDetailDifficulty y) => y.CaseCount));
		introViewModel.registrationDetail = examRegisDetail;
		introViewModel.memberType = examRegisDetail.ExamScheduleRegistration.MembershipType;
		IntroViewModel data = introViewModel;
		int next = examLogRepository.Get((ExamLog x) => x.StatusId == 1 && x.ExamScheduleRegistrationDetailId == examRegisDetail.Id).Count();
		if (next > 0)
		{
			next = examLogRepository.Get((ExamLog x) => x.StatusId == 2 && x.ExamScheduleRegistrationDetailId == examRegisDetail.Id).Count();
			if (next > 0)
			{
				return RedirectToAction("Examination");
			}
			return Redirect(base.Url.Action("Rule") + "?Id=" + examRegisDetail.Id);
		}
		_ = examRegisDetail.ExamScheduleLocation.ExamSchedule.StartTime > DateTime.Now.TimeOfDay;
		return View(data);
	}

	[AuthorizeUser(Type = "Member")]
	public bool IsValidIp(string ip, int locationId)
	{
		Location location = regionRepository.GetLocations((Location x) => x.Id == locationId).FirstOrDefault();
		if (location == null)
		{
			return false;
		}
		string[] ips = (location.IpAddress ?? "").Split(',');
		bool valid = false;
		string[] array = ips;
		foreach (string temp in array)
		{
			string[] temps = temp.Split('-');
			if (temps.Length == 2)
			{
				valid = valid || IpAddressHelper.InRange(ip, temps[0], temps[1]);
			}
			else if (temps.Length == 1)
			{
				valid = valid || IpAddressHelper.InRange(ip, temps[0], temps[0]);
			}
		}
		return valid;
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Member")]
	public ActionResult Eligible()
	{
		if (!HasActiveExamSession((Member)base.Session[Key.MEMBER]))
			return ResponseJson("error", "Sesi ujian tidak aktif atau permintaan pindah perangkat sedang menunggu pengawas.");
		int examRegisId = ((base.Request["Id"] != null) ? int.Parse(base.Request["Id"]) : 0);
		if (examRegisId == 0)
		{
			return ResponseJson("redirect", "/");
		}
		ExamScheduleRegistrationDetail detail = examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.Id == examRegisId).FirstOrDefault();
		int? isIpAddressActive = detail.ExamScheduleLocation.IsIpAddressActive;
		int num = 1;
		if (isIpAddressActive.GetValueOrDefault() == num && isIpAddressActive.HasValue && !IsValidIp(base.Request.UserHostAddress, detail.ExamScheduleLocation.LocationId))
		{
			return ResponseJson("error", "Harap pastikan lokasi ujian anda sudah benar");
		}
		if (detail.ExamScheduleLocation.ExamSchedule.StartTime >= DateTime.Now.TimeOfDay)
		{
			return ResponseJson("error", "Ujian anda belum dimulai");
		}
		ExamScheduleVerification verification = detail?.ExamScheduleVerifications.OrderBy((ExamScheduleVerification x) => x.Date).LastOrDefault();
		if (verification == null)
		{
			return ResponseJson("error", "Registrasi ujian belum diverifikasi");
		}
		if (verification.Approved != 1)
		{
			return ResponseJson("error", "Registrasi ujian belum diterima");
		}
		if (IsNeedSynchronize(examRegisId))
		{
			return ResponseJson("error", "Maaf soal ujian ada belum lengkap, silahkan tanyakan pada pengawas ujian anda");
		}
		return ResponseJson("redirect", base.Url.Action("Examination"));
	}

	[AuthorizeUser(Type = "Member")]
	public bool IsNeedSynchronize(int registrationDetailId)
	{
		ExamScheduleRegistrationDetail item = examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.Id == registrationDetailId).FirstOrDefault();
		if (item.ExamCases.Count() <= 0)
		{
			return true;
		}
		ExamSchedule examSchedule = item.ExamScheduleLocation.ExamSchedule;
		ExamCase tempExamCase = item.ExamCases.LastOrDefault();
		CaseSetting caseSetting = (from x in caseSettingRepository.Get((CaseSetting x) => x.CourseId == examSchedule.CourseId)
								   where (x.ValidTo.HasValue && tempExamCase != null && x.ValidTo > tempExamCase.GeneratedAt) || !x.ValidTo.HasValue
								   orderby x.Id
								   select x).FirstOrDefault();
		foreach (CaseSettingDetail item2 in caseSetting.CaseSettingDetails)
		{
			foreach (CaseSettingDetailDifficulty item3 in item2.CaseSettingDetailDifficulties)
			{
				List<ExamCase> temp = item.ExamCases.Where((ExamCase x) => x.Case.CaseDifficultyId == item3.CaseDifficultyId && x.Case.CaseMakerDetail.CaseMaking.CaseTypeId == item2.CaseTypeId).ToList();
				if (item.ExamCases.Count() > 0 && item.ExamCases.Where((ExamCase x) => x.Case.CaseDifficultyId == item3.CaseDifficultyId && x.Case.CaseMakerDetail.CaseMaking.CaseTypeId == item2.CaseTypeId).Count() != item3.CaseCount)
				{
					return true;
				}
			}
		}
		return false;
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Member")]
	public ActionResult IsExam()
	{
		Member member = (Member)base.Session[Key.MEMBER];
		DateTime endRangeDate = DateTime.Now.AddMinutes(15.0);
		TimeSpan now = DateTime.Now.TimeOfDay;
		short status = 4;
		IEnumerable<ExamScheduleRegistrationDetail> examRegisDetails = from x in examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleRegistration.MemberId == member.Id && x.ExamScheduleLocation.ExamSchedule.ExamDate == ((DateTime)endRangeDate).Date && x.ExamScheduleLocation.ExamSchedule.StartTime <= ((DateTime)endRangeDate).TimeOfDay && x.ExamLogs.Where((ExamLog y) => y.StatusId == status).Count() <= 0)
																	   where x.ExamScheduleLocation.ExamSchedule.GetRealEndTime(member.Id) >= now
																	   select x;
		if (examRegisDetails.Where((ExamScheduleRegistrationDetail x) => x.ExamScheduleVerifications.Count() > 0 && x.ExamScheduleVerifications.LastOrDefault().Approved == 1).Count() > 0)
		{
			return ResponseJson("redirect", base.Url.Action("Intro"));
		}
		return ResponseJson("error", "Anda tidak memiliki jadwal ujian saat ini");
	}

	[AuthorizeUser(Type = "Member")]
	public ActionResult Rule()
	{
		if (!HasActiveExamSession((Member)base.Session[Key.MEMBER])) return RedirectToAction("Intro");
		int examRegisId = ((base.Request["Id"] != null) ? int.Parse(base.Request["Id"]) : 0);
		if (examRegisId == 0)
		{
			return ResponseJson("redirect", "/");
		}
		int next = examLogRepository.Get((ExamLog x) => x.StatusId == 2 && x.ExamScheduleRegistrationDetailId == examRegisId).Count();
		if (next > 0)
		{
			return RedirectToAction("Examination");
		}
		RuleViewModel ruleViewModel = new RuleViewModel();
		ruleViewModel.examId = examRegisId;
		ruleViewModel.rules = examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.Id == examRegisId).FirstOrDefault().ExamScheduleLocation.ExamSchedule.Course.Certification.Rule;
		ruleViewModel.ExamScheduleId = examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.Id == examRegisId).FirstOrDefault().ExamScheduleLocation.ExamScheduleId;
		RuleViewModel data = ruleViewModel;
		AddExamLog(1, examRegisId);
		return View(data);
	}

	[AuthorizeUser(Type = "Member")]
	public void AddExamLog(short status, int id)
	{
		if (examLogRepository.Get((ExamLog x) => x.ExamScheduleRegistrationDetailId == id && x.StatusId == status).Count() <= 0)
		{
			ExamLog log = new ExamLog
			{
				ExamScheduleRegistrationDetailId = id,
				StatusId = status,
				Time = DateTime.Now
			};
			examLogRepository.Add(log);
		}
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Member")]
	public ActionResult GetDuration(int detailId)
	{
		Member member = Session[Key.MEMBER] as Member;
		int? registrationDetailId = Session[Key.EXAM_REGISTRATION_DETAIL_ID] as int?;
		var detail = member == null || !registrationDetailId.HasValue ? null : DatabaseRepository.GetInstance().ExamScheduleRegistrationDetails
			.Where(x => x.Id == registrationDetailId.Value && x.ExamScheduleRegistration.MemberId == member.Id && x.ExamScheduleLocation.ExamScheduleId == detailId)
			.Select(x => new
			{
				Start = x.ExamScheduleLocation.ExamSchedule.ExamDate,
				StartTime = x.ExamScheduleLocation.ExamSchedule.StartTime,
				EndTime = x.ExamScheduleLocation.ExamSchedule.EndTime,
				ExtendMinutes = x.TimeExtensions.OrderBy(t => t.Id).Select(t => (int?)t.ExtendTime).FirstOrDefault(),
				LeftTime = x.TimeExtensions.OrderBy(t => t.Id).Select(t => t.LeftTime).FirstOrDefault()
			}).FirstOrDefault();
		if (detail == null) return new HttpStatusCodeResult(403);

		DateTime serverNow = DateTime.Now;
		DateTime start = detail.Start.Date.Add(detail.StartTime);
		DateTime end = detail.Start.Date.Add(detail.EndTime).AddMinutes(detail.ExtendMinutes ?? 0).Add(detail.LeftTime ?? TimeSpan.Zero);
		DateTime epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
		return ResponseJson("success", JsonSerialize(new
		{
			exam_start_time = (long)(start.ToUniversalTime() - epoch).TotalMilliseconds,
			exam_end_time = (long)(end.ToUniversalTime() - epoch).TotalMilliseconds,
			server_time = (long)(serverNow.ToUniversalTime() - epoch).TotalMilliseconds,
			remaining_seconds = Math.Max(0, (end - serverNow).TotalSeconds)
		}));
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Member")]
	public ActionResult GetRemaining(int detailId)
	{
		Member member = Session[Key.MEMBER] as Member;
		var schedule = member == null ? null : DatabaseRepository.GetInstance().ExamScheduleRegistrationDetails
			.Where(x => x.ExamScheduleRegistration.MemberId == member.Id && x.ExamScheduleLocation.ExamScheduleId == detailId)
			.Select(x => new { ExamDate = x.ExamScheduleLocation.ExamSchedule.ExamDate, StartTime = x.ExamScheduleLocation.ExamSchedule.StartTime })
			.FirstOrDefault();
		if (schedule == null) return new HttpStatusCodeResult(403);
		DateTime start = schedule.ExamDate.Date.Add(schedule.StartTime);
		DateTime now = DateTime.Now;
		DateTime epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
		return ResponseJson("success", JsonSerialize(new
		{
			exam_start_time = (long)(start.ToUniversalTime() - epoch).TotalMilliseconds,
			exam_end_time = (long)(start.ToUniversalTime() - epoch).TotalMilliseconds,
			server_time = (long)(now.ToUniversalTime() - epoch).TotalMilliseconds,
			remaining_seconds = Math.Max(0, (start - now).TotalSeconds)
		}));
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Member")]
	public ActionResult GetDoubleLoginWarning()
	{
		Member member = Session[Key.MEMBER] as Member;
		if (member == null) return new HttpStatusCodeResult(403);
		LoginExam activeLogin = loginExamRepository.GetActive(member.Id);
		bool transferPendingOnPreviousDevice = LoginExamRepository.IsTransferPending(activeLogin) &&
			string.Equals(LoginExamRepository.GetSessionToken(activeLogin.Token), Session.SessionID, StringComparison.Ordinal);
		bool exitPreviousDevice = LoginExamRepository.IsTransferApproved(activeLogin) &&
			string.Equals(activeLogin.TransferSessionToken, Session.SessionID, StringComparison.Ordinal);
		bool currentSessionIsActive = activeLogin != null && !LoginExamRepository.IsTransferPending(activeLogin) &&
			string.Equals(LoginExamRepository.GetSessionToken(activeLogin.Token), Session.SessionID, StringComparison.Ordinal);
		var detection = Session["IN EXAM"] == null || !currentSessionIsActive ? null :
			deviceTransferHistoryRepository.GetLatestMemberDetection(activeLogin.Id, member.Id, DateTime.Now.AddMinutes(-30));
		return ResponseJson("success", JsonSerialize(new
		{
			detected = detection != null,
			eventId = detection == null ? 0 : detection.Id,
			detectedAt = detection == null ? string.Empty : detection.RequestedAt.ToString("dd-MM-yyyy HH:mm:ss"),
			transferPending = transferPendingOnPreviousDevice,
			exitPreviousDevice,
			transferId = transferPendingOnPreviousDevice || exitPreviousDevice ? activeLogin.Id : 0
		}));
	}

	[AuthorizeUser(Type = "Member")]
	public async Task<ActionResult> Examination(int caseType = 0, int caseNumber = 0)
	{
		Member member = (Member)base.Session[Key.MEMBER];
		if (!HasActiveExamSession(member)) return RedirectToAction("Intro");
		DateTime endRangeDate = DateTime.Now.AddMinutes(15.0);
		TimeSpan time = DateTime.Now.TimeOfDay;
		short status = 4;
		ExamScheduleRegistrationDetail examRegisDetail = null;
		TimeSpan now = DateTime.Now.TimeOfDay;
		if (base.Session[Key.EXAM_REGISTRATION_DETAIL_ID] == null)
		{
			List<ExamScheduleRegistrationDetail> examRegisDetails = (from x in examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleRegistration.MemberId == member.Id && x.ExamScheduleLocation.ExamSchedule.ExamDate == ((DateTime)endRangeDate).Date && x.ExamScheduleLocation.ExamSchedule.StartTime <= ((DateTime)endRangeDate).TimeOfDay && x.ExamLogs.Where((ExamLog y) => y.StatusId == status).Count() <= 0)
																	 where x.ExamScheduleLocation.ExamSchedule.GetRealEndTime(member.Id) >= now
																	 select x).ToList();
			if (examRegisDetails.Count == 0)
			{
				return Redirect("/");
			}
			examRegisDetail = examRegisDetails.FirstOrDefault();
			ExamScheduleVerification verification = ((examRegisDetail == null) ? null : examRegisDetail.ExamScheduleVerifications.OrderBy((ExamScheduleVerification x) => x.Date).LastOrDefault());
			if (verification == null)
			{
				return Redirect("/");
			}
			if (verification.Approved != 1)
			{
				return Redirect("/");
			}
			base.Session[Key.EXAM_REGISTRATION_DETAIL_ID] = examRegisDetail.Id;
		}
		else
		{
			int examRegisDetailId = (int)base.Session[Key.EXAM_REGISTRATION_DETAIL_ID];
			examRegisDetail = examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.Id == examRegisDetailId).FirstOrDefault();
			if (examRegisDetail.ExamScheduleRegistration.MemberId != member.Id || examRegisDetail.ExamScheduleLocation.ExamSchedule.GetRealEndTime(member.Id) < time)
			{
				base.Session["IN EXAM"] = null;
				base.Session["ALREADY EXAM"] = null;
				string memberId = member.Id;
				deviceTransferHistoryRepository.ResolveOpenForMember(memberId, DateTime.Now);
				foreach (LoginExam item in (await loginExamRepository.GetAsync((LoginExam x) => x.MemberId == memberId)).ToList())
				{
					await loginExamRepository.DeleteAsync(item);
				}
				ExamLog log = new ExamLog();
				log.ExamScheduleRegistrationDetailId = examRegisDetailId;
				log.StatusId = 4;
				log.Time = DateTime.Now;
				examLogRepository.Add(log);
				return Redirect("/Exam/Detail");
			}
		}
		ExamViewModel data = new ExamViewModel
		{
			Member = (Member)base.Session[Key.MEMBER],
			registrationDetail = examRegisDetail
		};
		if (examRegisDetail.ExamScheduleLocation.ExamSchedule.StartTime <= time)
		{
			_ = DateTime.Now - DateTime.Today;
			int minutes = examRegisDetail.ExamScheduleLocation.ExamSchedule.Course.CaseSettings.FirstOrDefault().CaseSettingDetails.Sum((CaseSettingDetail x) => x.Duration);
			minutes += ((examRegisDetail.TimeExtensions.Count > 0) ? examRegisDetail.TimeExtensions.FirstOrDefault().ExtendTime : 0);
			data.end = examRegisDetail.ExamScheduleLocation.ExamSchedule.ExamDate.Add(examRegisDetail.ExamScheduleLocation.ExamSchedule.StartTime.Add(new TimeSpan(0, minutes, 0)));
			data.cases = ((examRegisDetail.ExamCases.Count() <= 0) ? new List<ExamCase>() : examRegisDetail.ExamCases.ToList());
			if (base.Session["JUST ANSWERED"] != null)
			{
				base.Session["JUST ANSWERED"] = null;
			}
			if (caseType == 0 || caseNumber == 0)
			{
				data.Case = data.cases.FirstOrDefault();
			}
			else
			{
				data.Case = data.cases.Where((ExamCase x) => x.Case.CaseMakerDetail.CaseMaking.CaseTypeId == caseType).ElementAt(caseNumber - 1);
			}
			AddExamLog(2, examRegisDetail.Id);
			AddExamLog(3, examRegisDetail.Id);
			ExamViewModel examViewModel = data;
			examViewModel.StudentAnswerNotChoice = await data.GetStudentAnswerAsync(data.Case.Id);
			data.StudentAnswerChoices = new List<AnswerChoice>();
			foreach (CaseChoice item3 in data.Case.Case.CaseChoices.ToList())
			{
				List<AnswerChoice> studentAnswerChoices = data.StudentAnswerChoices;
				AnswerChoice answerChoice = new AnswerChoice
				{
					ChoiceId = item3.Id
				};
				AnswerChoice answerChoice2 = answerChoice;
				answerChoice2.IsCorrect = await data.GetStudentAnswerAsync(item3.Id, data.Case.Id);
				studentAnswerChoices.Add(answerChoice);
			}
			return View(data);
		}
		List<ExamLog> logs = (await examLogRepository.GetAsync((ExamLog x) => x.ExamScheduleRegistrationDetailId == examRegisDetail.Id)).ToList();
		foreach (ExamLog item2 in logs)
		{
			await examLogRepository.DeleteAsync(item2);
		}
		return Redirect("/");
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Member")]
	public async Task<ActionResult> Examination(ExamPostViewModel data)
	{
		Member member = (Member)base.Session[Key.MEMBER];
		if (!HasActiveExamSession(member)) return ResponseJson("error", "Sesi ujian tidak aktif atau menunggu persetujuan pengawas.");
		if (data.answers == null || data.answers.Count() <= 0)
		{
			return ResponseJson("redirect", base.Url.Action("Examination"));
		}
		ExamSchedule examSchedule = examCaseRepository.Find(data.answers.FirstOrDefault().Key).ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule;
		DateTime end = examSchedule.ExamDate.Date.Add(examSchedule.GetRealEndTime(member.Id));
		if (DateTime.Now > end.AddSeconds(30.0))
		{
			return ResponseJson("redirect", base.Url.Action("Examination"));
		}
		Dictionary<int, string> answers = data.answers;
		DateTime answerTime = DateTime.Now;
		List<ExamAnswer> examAnswers = new List<ExamAnswer>();
		if (answers != null)
		{
			foreach (KeyValuePair<int, string> answer in answers)
			{
				ExamAnswer examAnswer2 = new ExamAnswer
				{
					ExamCaseId = answer.Key,
					MemberId = member.Id,
					Time = answerTime
				};
				if (int.TryParse(answer.Value, out var choice))
				{
					examAnswer2.AnswerChoiceId = choice;
				}
				else
				{
					examAnswer2.Answer = answer.Value;
				}
				examAnswers.Add(examAnswer2);
			}
		}
		foreach (ExamAnswer item in examAnswers)
		{
			if ((await examAnswerRepository.GetAsync((ExamAnswer x) => x.ExamCaseId == item.ExamCaseId && x.MemberId == item.MemberId)).Count() > 0)
			{
				if ((item.Answer != null && item.Answer != "") || (item.AnswerChoiceId.HasValue && item.AnswerChoiceId != 0))
				{
					ExamAnswer examAnswer = (await examAnswerRepository.GetAsync((ExamAnswer x) => x.ExamCaseId == item.ExamCaseId && x.MemberId == item.MemberId)).FirstOrDefault();
					examAnswer.Answer = item.Answer;
					examAnswer.AnswerChoiceId = item.AnswerChoiceId;
					examAnswer.Time = item.Time;
					await examAnswerRepository.UpdateAsync(examAnswer);
				}
			}
			else if ((item.Answer != null && item.Answer != "") || (item.AnswerChoiceId.HasValue && item.AnswerChoiceId != 0))
			{
				await examAnswerRepository.AddAsync(item);
			}
		}
		if (examAnswers.Count() > 0)
		{
			base.Session["JUST ANSWERED"] = examAnswers.FirstOrDefault().ExamCaseId;
		}
		ExamCase temp = examCaseRepository.Find(examAnswers.FirstOrDefault().ExamCaseId);
		int caseTypeId = temp.Case.CaseMakerDetail.CaseMaking.CaseTypeId;
		int num = (from x in temp.ExamScheduleRegistrationDetail.ExamCases
				   where x.Case.CaseMakerDetail.CaseMaking.CaseTypeId == caseTypeId
				   orderby x.Id
				   select x).ToList().FindIndex((ExamCase x) => x.Id == temp.Id) + 1;
		if (temp.ExamScheduleRegistrationDetail.ExamCases.Where((ExamCase x) => x.Case.CaseMakerDetail.CaseMaking.CaseTypeId == caseTypeId).Count() == num)
		{
			if (temp.ExamScheduleRegistrationDetail.ExamCases.LastOrDefault().Case.CaseMakerDetail.CaseMaking.CaseTypeId != caseTypeId)
			{
				caseTypeId = (from x in temp.ExamScheduleRegistrationDetail.ExamCases.Select((ExamCase x) => x.Case.CaseMakerDetail.CaseMaking.CaseTypeId).Distinct()
							  where x > caseTypeId
							  select x).FirstOrDefault();
				num = 1;
			}
		}
		else
		{
			num++;
		}
		return ResponseJson("redirect", base.Url.Action("Examination") + "?caseType=" + caseTypeId + "&caseNumber=" + num);
	}

	[AuthorizeUser(Type = "Tutor")]
	public ActionResult Report()
	{
		User member = (User)base.Session[Key.TUTOR];
		User user = userRepository.Get((User x) => x.Id == member.Id).FirstOrDefault();
		List<ExamScheduleLocation> examLocations = examScheduleRepository.GetLocations((ExamScheduleLocation esl) => esl.ExamScheduleLocationInvigilators.Select((ExamScheduleLocationInvigilator us) => us.UserId).Contains(user.Id) && esl.ExamSchedule.ExamDate == DateTime.Now.Date && esl.ExamSchedule.EndTime <= DateTime.Now.TimeOfDay).ToList();
		if (examLocations.Count == 0)
		{
			return Redirect("/");
		}
		ReportViewModel data = new ReportViewModel
		{
			certifications = certificationRepository.Get(),
			examLocation = examLocations.First()
		};
		return View(data);
	}

	[AuthorizeUser(Type = "Member")]
	public ActionResult Detail()
	{
		Dictionary<string, KeyValuePair<int, int>> data = new Dictionary<string, KeyValuePair<int, int>>();
		int id = ((base.Session[Key.EXAM_REGISTRATION_DETAIL_ID] == null) ? (-1) : ((int)base.Session[Key.EXAM_REGISTRATION_DETAIL_ID]));
		ExamScheduleRegistrationDetail examScheduleRegistrationDetail = examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.Id == id).FirstOrDefault();
		if (examScheduleRegistrationDetail == null)
		{
			return RedirectToAction("Intro", "Exam");
		}
		int courseId = examScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.CourseId;
		ExamCase tempExamCase = examCaseRepository.Get((ExamCase x) => x.ExamScheduleRegistrationDetailId == (int?)examScheduleRegistrationDetail.Id).FirstOrDefault();
		CaseSetting caseSetting = (from x in caseSettingRepository.Get((CaseSetting x) => x.CourseId == courseId)
								   where (x.ValidTo.HasValue && tempExamCase != null && x.ValidTo > tempExamCase.GeneratedAt) || !x.ValidTo.HasValue
								   orderby x.Id
								   select x).FirstOrDefault();
		foreach (CaseSettingDetail item in caseSetting.CaseSettingDetails)
		{
			int caseCount = item.CaseSettingDetailDifficulties.Sum((CaseSettingDetailDifficulty x) => x.CaseCount);
			string memberId = ((Member)base.Session[Key.MEMBER]).EmailIAI;
			int answerCount = (from x in examScheduleRegistrationDetail.ExamCases.Where((ExamCase x) => x.Case.CaseMakerDetail.CaseMaking.CaseTypeId == item.CaseTypeId).SelectMany((ExamCase x) => x.ExamAnswers)
							   where x.MemberId == memberId
							   select x).Count();
			data.Add(item.CaseType.Name, new KeyValuePair<int, int>(answerCount, caseCount));
		}
		DetailViewModel detailViewModel = new DetailViewModel
		{
			ExamDetails = data
		};
		base.Session[Key.EXAM_REGISTRATION_DETAIL_ID] = null;
		return View(detailViewModel);
	}

	[AuthorizeUser(Type = "Member")]
	public ActionResult GetFinishData()
	{
		Dictionary<string, KeyValuePair<int, int>> data = new Dictionary<string, KeyValuePair<int, int>>();
		int id = ((base.Session[Key.EXAM_REGISTRATION_DETAIL_ID] == null) ? (-1) : ((int)base.Session[Key.EXAM_REGISTRATION_DETAIL_ID]));
		ExamScheduleRegistrationDetail examScheduleRegistrationDetail = examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.Id == id).FirstOrDefault();
		if (examScheduleRegistrationDetail == null)
		{
			return ResponseJson("redirect", base.Url.Action("Intro", "Exam"));
		}
		int courseId = examScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.CourseId;
		ExamCase tempExamCase = examCaseRepository.Get((ExamCase x) => x.ExamScheduleRegistrationDetailId == (int?)examScheduleRegistrationDetail.Id).FirstOrDefault();
		CaseSetting caseSetting = (from x in caseSettingRepository.Get((CaseSetting x) => x.CourseId == courseId)
								   where (x.ValidTo.HasValue && tempExamCase != null && x.ValidTo > tempExamCase.GeneratedAt) || !x.ValidTo.HasValue
								   orderby x.Id
								   select x).FirstOrDefault();
		foreach (CaseSettingDetail item in caseSetting.CaseSettingDetails)
		{
			int caseCount = item.CaseSettingDetailDifficulties.Sum((CaseSettingDetailDifficulty x) => x.CaseCount);
			string memberId = ((Member)base.Session[Key.MEMBER]).EmailIAI;
			int answerCount = (from x in examScheduleRegistrationDetail.ExamCases.Where((ExamCase x) => x.Case.CaseMakerDetail.CaseMaking.CaseTypeId == item.CaseTypeId).SelectMany((ExamCase x) => x.ExamAnswers)
							   where x.MemberId == memberId
							   select x).Count();
			data.Add(item.CaseType.Name, new KeyValuePair<int, int>(answerCount, caseCount));
		}
		return ResponseJson("success", JsonSerialize(data));
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Member")]
	public ActionResult FinishExam(int detailId)
	{
		Member member = Session[Key.MEMBER] as Member;
		int? currentDetailId = Session[Key.EXAM_REGISTRATION_DETAIL_ID] as int?;
		if (member == null || !currentDetailId.HasValue || currentDetailId.Value != detailId || !HasActiveExamSession(member))
			return new HttpStatusCodeResult(403);
		if (!examScheduleRegistrationRepository.GetRegistrationDetails(x => x.Id == detailId && x.ExamScheduleRegistration.MemberId == member.Id).Any())
			return new HttpStatusCodeResult(403);
		if (!examLogRepository.Get(x => x.ExamScheduleRegistrationDetailId == detailId && x.StatusId == 4).Any())
		{
			ExamLog log = new ExamLog();
			log.ExamScheduleRegistrationDetailId = detailId;
			log.StatusId = 4;
			log.Time = DateTime.Now;
			examLogRepository.Add(log);
		}
		base.Session["IN EXAM"] = null;
		base.Session["ALREADY EXAM"] = null;
		string memberId = member.Id;
		deviceTransferHistoryRepository.ResolveOpenForMember(memberId, DateTime.Now);
		foreach (LoginExam item in loginExamRepository.Get((LoginExam x) => x.MemberId == memberId).ToList())
		{
			loginExamRepository.Delete(item);
		}
		return ResponseJson("successAndRedirect", "Ujian anda sudah selesai", base.Url.Action("Detail", "Exam"));
	}

	private bool HasActiveExamSession(Member member)
	{
		if (member == null) return false;
		LoginExam active = loginExamRepository.GetActive(member.Id);
		return active != null && !LoginExamRepository.IsTransferPending(active) && LoginExamRepository.GetSessionToken(active.Token) == base.Session.SessionID;
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Member")]
	public ActionResult RequestDeviceTransfer(string reason)
	{
		Member member = (Member)base.Session[Key.MEMBER];
		LoginExam active = member == null ? null : loginExamRepository.GetActive(member.Id);
		if (active == null || LoginExamRepository.GetSessionToken(active.Token) == base.Session.SessionID)
			return ResponseJson("error", "Sesi ujian aktif tidak ditemukan.");
		if (!LoginExamRepository.IsTransferPending(active))
		{
			active.Token = "TRANSFER_PENDING|" + LoginExamRepository.GetSessionToken(active.Token);
			active.Expire = DateTime.Now.AddHours(12);
		}
		active.TransferReason = (reason ?? string.Empty).Trim();
		active.TransferSessionToken = base.Session.SessionID;
		DateTime requestedAt = DateTime.Now;
		using (var transaction = DatabaseRepository.GetInstance().Database.BeginTransaction())
		{
			if (loginExamRepository.Update(active) != 0)
			{
				transaction.Rollback();
				return ResponseJson("error", "Permintaan gagal disimpan. Silakan coba lagi atau hubungi pengawas.");
			}
			if (deviceTransferHistoryRepository.AddRequest(active.Id, member.Id, active.TransferReason, requestedAt) != 1)
			{
				transaction.Rollback();
				return ResponseJson("error", "Riwayat permintaan gagal disimpan. Silakan hubungi pengawas.");
			}
			transaction.Commit();
		}
		base.Session["ALREADY EXAM"] = "TRANSFER_PENDING";
		base.Session["DEVICE_TRANSFER_LOGIN_EXAM_ID"] = active.Id;
		return ResponseJson("successAndRedirect", "Permintaan pindah perangkat dikirim ke pengawas.", base.Url.Action("Intro"));
	}

	[HttpGet]
	[AuthorizeUser(Type = "Member")]
	public ActionResult GetDeviceTransferStatus(int loginExamId)
	{
		Member member = Session[Key.MEMBER] as Member;
		if (member == null) return new HttpStatusCodeResult(403);
		int? pendingRequestId = Session["DEVICE_TRANSFER_LOGIN_EXAM_ID"] as int?;
		if (!pendingRequestId.HasValue || pendingRequestId.Value != loginExamId)
			return new HttpStatusCodeResult(403);

		string status = deviceTransferHistoryRepository.GetLatestRequestStatus(loginExamId, member.Id);
		if (status == null) status = "Unavailable";
		string role = null;
		LoginExam request = loginExamRepository.Find(loginExamId);
		if (request != null && request.MemberId == member.Id)
		{
			string sessionId = Session.SessionID;
			if (status == "Pending" && !LoginExamRepository.IsTransferPending(request))
				status = "Unavailable";
			if (status == "Pending")
			{
				if (string.Equals(request.TransferSessionToken, sessionId, StringComparison.Ordinal)) role = "Requester";
				else if (string.Equals(LoginExamRepository.GetSessionToken(request.Token), sessionId, StringComparison.Ordinal)) role = "PreviousDevice";
			}
			else if (status == "Approved")
			{
				if (string.Equals(LoginExamRepository.GetSessionToken(request.Token), sessionId, StringComparison.Ordinal)) role = "Requester";
				else if (string.Equals(request.TransferSessionToken, sessionId, StringComparison.Ordinal)) role = "PreviousDevice";
			}
			else if (status == "Rejected")
			{
				if (string.Equals(request.TransferSessionToken, sessionId, StringComparison.Ordinal)) role = "Requester";
				else if (string.Equals(LoginExamRepository.GetSessionToken(request.Token), sessionId, StringComparison.Ordinal)) role = "PreviousDevice";
			}
		}
		if (status != "Unavailable" && role == null) return new HttpStatusCodeResult(403);
		return Json(new { status, role }, JsonRequestBehavior.AllowGet);
	}

	[HttpGet]
	[AuthorizeUser(Type = "Member")]
	public ActionResult ExitTransferDevice(int loginExamId)
	{
		Member member = Session[Key.MEMBER] as Member;
		LoginExam request = member == null ? null : loginExamRepository.Find(loginExamId);
		if (request == null || request.MemberId != member.Id)
			return new HttpStatusCodeResult(403);

		string status = deviceTransferHistoryRepository.GetLatestRequestStatus(loginExamId, member.Id);
		string previousSessionToken = LoginExamRepository.GetSessionToken(request.Token);
		bool exitPreviousDevice = status == "Approved" && LoginExamRepository.IsTransferApproved(request) &&
			string.Equals(request.TransferSessionToken, Session.SessionID, StringComparison.Ordinal) &&
			!string.Equals(previousSessionToken, Session.SessionID, StringComparison.Ordinal);
		bool exitRejectedRequester = status == "Rejected" &&
			string.Equals(request.TransferSessionToken, Session.SessionID, StringComparison.Ordinal) &&
			!string.Equals(previousSessionToken, Session.SessionID, StringComparison.Ordinal);
		if (!exitPreviousDevice && !exitRejectedRequester)
			return new HttpStatusCodeResult(403);

		deviceTransferHistoryRepository.ResolveOpenForMember(member.Id, DateTime.Now);
		Session[Key.MEMBER] = null;
		Session[Key.LOGIN_TYPE] = null;
		Session[Key.USER_NAME] = null;
		Session[Key.USER_PHOTO] = null;
		Session["IN EXAM"] = null;
		Session["SEB_DETECTED"] = null;
		Session["SEB_API_VERIFIED"] = null;
		Session.Abandon();
		return Redirect("https://safeexambrowser.org/exit/");
	}

	[AuthorizeUser(Type = "Tutor")]
	public JsonResult GetReport(int examLocationId)
	{
		ExamScheduleLocation location = examScheduleRepository.GetLocations((ExamScheduleLocation x) => x.Id == examLocationId).FirstOrDefault();
		string data = JsonSerialize(location);
		return Json(data, JsonRequestBehavior.AllowGet);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Tutor")]
	public ActionResult GetByCourseAndDate(int id, DateTime date)
	{
		var schedules = from x in examScheduleRepository.Get((ExamSchedule s) => s.CourseId == id)
						where x.ExamDate.ToString("dd MMMM yyyy") == date.Date.ToString("dd MMMM yyyy")
						select new
						{
							Id = x.Id,
							StartTime = x.StartTime.ToTime(),
							EndTime = x.EndTime.ToTime()
						};
		string data = JsonSerialize(schedules);
		return ResponseJson("success", data);
	}
}
