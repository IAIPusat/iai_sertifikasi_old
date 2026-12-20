// IAICertification, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null
// IAICertification.Controllers.ExamScoreController
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using CrystalDecisions.CrystalReports.Engine;
using CrystalDecisions.Shared;
using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Controllers;
using IAICertification.Extensions;
using IAICertification.Helpers;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.ExamScore;
using IAICertification.WebServices;

public class ExamScoreController : BaseController
{
	private CertificationRepository certificationRepository;

	private CaseTypeRepository caseTypeRepository;

	private CaseSettingRepository caseSettingRepository;

	private ExamCaseRepository examCaseRepository;

	private CourseRepository courseRepository;

	private YudisiumRepository yudisiumRepository;

	private ExamScheduleRepository examScheduleRepository;

	private ExamCorrectorRepository examCorrectorRepository;

	private UserRepository userRepository;

	private ExamScoreRepository examScoreRepository;

	private MemberWebService memberWebService;

	private NotificationRepository notificationRepository;

	private EmailRepository emailRepository;

	private ExamScheduleRegistrationRepository examScheduleRegistrationRepository;

	private ExamAnswerRepository examAnswerRepository;

	private ExamResultRepository examResultRepository;

	private RegionRepository regionRepository;

	public ExamScoreController()
	{
		certificationRepository = CertificationRepository.GetInstance();
		caseTypeRepository = CaseTypeRepository.GetInstance();
		caseSettingRepository = CaseSettingRepository.GetInstance();
		examCaseRepository = ExamCaseRepository.GetInstance();
		courseRepository = CourseRepository.GetInstance();
		yudisiumRepository = YudisiumRepository.GetInstance();
		examScheduleRepository = ExamScheduleRepository.GetInstance();
		examCorrectorRepository = ExamCorrectorRepository.GetInstance();
		userRepository = UserRepository.GetInstance();
		examScoreRepository = ExamScoreRepository.GetInstance();
		memberWebService = MemberWebService.GetInstance();
		notificationRepository = NotificationRepository.GetInstance();
		emailRepository = EmailRepository.GetInstance();
		examScheduleRegistrationRepository = ExamScheduleRegistrationRepository.GetInstance();
		examAnswerRepository = ExamAnswerRepository.GetInstance();
		examResultRepository = ExamResultRepository.GetInstance();
		regionRepository = RegionRepository.GetInstance();
	}

	[AuthorizeUser(Type = "Tutor")]
	public User CurrTutor()
	{
		return (User)base.Session[Key.TUTOR];
	}

	[AuthorizeUser(Type = "Member")]
	public Member CurrMember()
	{
		return (Member)base.Session[Key.MEMBER];
	}

	[AuthorizeUser(Type = "Member")]
	public FileResult DownloadCertificate(int cId)
	{
		Member member = (Member)base.Session[Key.MEMBER];
		Certification c = certificationRepository.Find(cId);
		string reportName = c.CertificateTemplate;
		string memberId = CurrMember().EmailIAI;
		ReportDocument reportDocument = new ReportDocument();
		reportDocument.Load(Path.Combine(base.Server.MapPath("~/Certificates"), reportName));
		Dictionary<Certification, DateTime> result = new Dictionary<Certification, DateTime>();
		int flag = 0;
		foreach (Course item2 in c.Courses.ToList())
		{
			List<Yudisium> yudisiums = (from x in (from x in examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleRegistration.MemberId == memberId && x.ExamScheduleLocation.ExamSchedule.CourseId == item2.Id).ToList()
												   where IsPass(x.ExamScheduleLocation.ExamScheduleId, memberId) == "Lulus"
												   where (from y in x.Yudisiums
														  orderby y.Date descending
														  where y.Approved == 1
														  select y).Count() > 0
												   select x).SelectMany((ExamScheduleRegistrationDetail x) => x.Yudisiums)
										orderby x.Date descending
										select x).ToList();
			if (yudisiums.Count() <= 0)
			{
				flag = 1;
			}
		}
		if (flag == 0)
		{
			Yudisium yudisium = (from x in examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleRegistration.MemberId == memberId && x.ExamScheduleLocation.ExamSchedule.Course.CertificationId == c.Id).SelectMany((ExamScheduleRegistrationDetail x) => x.Yudisiums)
								 orderby x.Date descending
								 select x).FirstOrDefault();
			result.Add(c, yudisium.Date);
		}
		var res = result.Select((KeyValuePair<Certification, DateTime> x) => new
		{
			KodeSertifikasi = x.Key.Code,
			NamaSertifikasi = x.Key.Name,
			LogoSertifikasi = x.Key.Image,
			MasaBerlakuSertifikasi = x.Key.Duration,
			DeskripsiSertifikasi = x.Key.Description,
			JumlahSubjekUjianSertifikasi = x.Key.Courses.Count(),
			NamaPeserta = member.Name,
			FotoPeserta = member.Photo,
			EmailPeserta = member.Email,
			EmailIAIPeserta = member.EmailIAI,
			JenisKelaminPeserta = member.Gender,
			TempatLahirPeserta = member.BirthPlace,
			TanggalLahirPeserta = member.BirthDate.Day,
			TanggalLahirPesertaTextIndo = NumberHelper.ToText(member.BirthDate.Day).Trim(),
			TanggalLahirPesertaTextEng = NumberHelper.ToDateWordsEng(member.BirthDate.Day),
			BulanLahirPeserta = member.BirthDate.Month,
			BulanLahirPesertTextIndo = NumberHelper.ToMonth(member.BirthDate.Month),
			BulanLahirPesertaTextEng = NumberHelper.ToMonthEng(member.BirthDate.Month),
			TahunLahirPeserta = member.BirthDate.Year,
			TahunLahirPesertaTextIndo = NumberHelper.ToText(member.BirthDate.Year).Trim(),
			TahunLahirPesertaTextEng = NumberHelper.ToTextEng(member.BirthDate.Year),
			NoKTPPeserta = member.IDCardNumber,
			TanggalLulus = x.Value.Day,
			TanggalLulusTextIndo = NumberHelper.ToText(x.Value.Day).Trim(),
			TanggalLulusTextEng = NumberHelper.ToDateWordsEng(x.Value.Day),
			BulanLulus = x.Value.Month,
			BulanLulusTextIndo = NumberHelper.ToMonth(x.Value.Month),
			BulanLulusTextEng = NumberHelper.ToMonthEng(x.Value.Month),
			TahunLulus = x.Value.Year,
			TahunLulusTextIndo = NumberHelper.ToText(x.Value.Year).Trim(),
			TahunLulusTextEng = NumberHelper.ToTextEng(x.Value.Year)
		}).ToList();
		reportDocument.SetDataSource(res);
		base.Response.Buffer = false;
		base.Response.ClearContent();
		base.Response.ClearHeaders();
		Stream stream = reportDocument.ExportToStream(ExportFormatType.PortableDocFormat);
		stream.Seek(0L, SeekOrigin.Begin);
		return File(stream, "application/pdf", reportName.Replace(".rpt", ".pdf"));
	}

	[AuthorizeUser(Type = "Admin")]
	public User CurrAdmin()
	{
		return (User)base.Session[Key.ADMIN];
	}

	[AuthorizeUser(Type = "Tutor")]
	public async Task<ActionResult> Create()
	{
		int USERID = CurrTutor().Id;
		int.TryParse(base.Request.QueryString["id"], out var examRegisId);
		if (examRegisId == 0)
		{
			return RedirectToAction("Detail", "Marking");
		}
		ExamScheduleRegistrationDetail detail = examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.Id == examRegisId).FirstOrDefault();
		if (detail == null)
		{
			return RedirectToAction("Detail", "Marking");
		}
		Member member = default(Member);
		_ = member;
		member = await memberWebService.GetMember(base.Request, detail.ExamScheduleRegistration.MemberId);
		CreateViewModel model = new CreateViewModel();
		model.EssayScores = new Dictionary<int, SubmitScore>();
		model.CasesScores = new Dictionary<int, SubmitScore>();
		List<ExamAnswer> essayAnswers = new List<ExamAnswer>();
		List<ExamCase> essayCase = detail.ExamCases.Where((ExamCase x) => x.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "isian").ToList();
		foreach (ExamCase c2 in essayCase)
		{
			ExamAnswer ans2 = examAnswerRepository.Get((ExamAnswer x) => x.ExamCaseId == c2.Id && x.MemberId == member.Id).FirstOrDefault();
			if (ans2 != null)
			{
				essayAnswers.Add(ans2);
			}
			ExamScore examScore2 = ((examScoreRepository.Get((ExamScore x) => x.ExamCaseId == c2.Id && x.MemberId == member.Id && x.CorrectorId == USERID).Count() <= 0) ? new ExamScore
			{
				Score = 0,
				Notes = ""
			} : examScoreRepository.Get((ExamScore x) => x.ExamCaseId == c2.Id && x.MemberId == member.Id && x.CorrectorId == USERID).FirstOrDefault());
			model.EssayScores.Add(c2.Id, new SubmitScore
			{
				Score = examScore2.Score,
				Notes = examScore2.Notes
			});
		}
		List<ExamAnswer> casesAnswers = new List<ExamAnswer>();
		List<ExamCase> casesCase = detail.ExamCases.Where((ExamCase x) => x.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "kasus").ToList();
		foreach (ExamCase c in casesCase)
		{
			ExamAnswer ans = examAnswerRepository.Get((ExamAnswer x) => x.ExamCaseId == c.Id && x.MemberId == member.Id).FirstOrDefault();
			if (ans != null)
			{
				casesAnswers.Add(ans);
			}
			ExamScore examScore = ((examScoreRepository.Get((ExamScore x) => x.ExamCaseId == c.Id && x.MemberId == member.Id && x.CorrectorId == USERID).Count() <= 0) ? new ExamScore
			{
				Score = 0,
				Notes = ""
			} : examScoreRepository.Get((ExamScore x) => x.ExamCaseId == c.Id && x.MemberId == member.Id && x.CorrectorId == USERID).FirstOrDefault());
			model.CasesScores.Add(c.Id, new SubmitScore
			{
				Score = examScore.Score,
				Notes = examScore.Notes
			});
		}
		model.ExamScheduleRegistrationId = examRegisId;
		model.MemberId = member.MemberId;
		model.MemberName = member.Name;
		model.EssayCases = essayCase;
		model.EssayAnswers = essayAnswers;
		model.CasesCases = casesCase;
		model.CasesAnswers = casesAnswers;
		model.USERID = USERID;
		return View(model);
	}

	[AuthorizeUser(Type = "Member")]
	public ActionResult Detail()
	{
		string memberId = CurrMember().EmailIAI;
		List<ExamScheduleRegistrationDetail> registrations = examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleRegistration.MemberId == memberId).Distinct().ToList();
		DetailViewModel data = new DetailViewModel
		{
			Certifications = registrations.Select((ExamScheduleRegistrationDetail x) => x.ExamScheduleLocation.ExamSchedule.Course.Certification).Distinct().ToList(),
			CertificationMembers = registrations.SelectMany((ExamScheduleRegistrationDetail x) => x.ExamScheduleLocation.ExamSchedule.Course.Certification.CertificationMembers.Where((CertificationMember y) => y.MemberId == memberId).Distinct()).Distinct().ToList(),
			Periods = registrations.Select((ExamScheduleRegistrationDetail x) => x.ExamScheduleLocation.ExamSchedule.Period).Distinct().ToList(),
			MemberId = CurrMember().EmailIAI
		};
		if (base.Session[Key.DETAIL_EXAM_RESULT] != null)
		{
			data.ExamScheduleRegistrationDetails = (List<ExamScheduleRegistrationDetail>)base.Session[Key.DETAIL_EXAM_RESULT];
			DetailPostViewModel t = (DetailPostViewModel)base.Session[Key.DETAIL_EXAM_RESULT_SEARCH];
			base.TempData["CertificationId"] = t.CertificationId;
			base.TempData["ExamMemberId"] = t.ExamMemberId;
			base.TempData["PeriodId"] = t.PeriodId;
			HttpSessionStateBase session = base.Session;
			string dETAIL_EXAM_RESULT = Key.DETAIL_EXAM_RESULT;
			object value = (base.Session[Key.DETAIL_EXAM_RESULT_SEARCH] = null);
			session[dETAIL_EXAM_RESULT] = value;
		}
		return View(data);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Member")]
	public ActionResult Detail(DetailPostViewModel temp)
	{
		string memberId = CurrMember().EmailIAI;
		base.Session[Key.DETAIL_EXAM_RESULT_SEARCH] = temp;
		base.Session[Key.DETAIL_EXAM_RESULT] = (from x in examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleRegistration.MemberId == memberId && ((temp.CertificationId == 0) ? true : (x.ExamScheduleLocation.ExamSchedule.Course.CertificationId == temp.CertificationId)) && ((temp.PeriodId == 0) ? true : (x.ExamScheduleLocation.ExamSchedule.PeriodId == temp.PeriodId)) && x.Yudisiums.OrderByDescending((Yudisium y) => y.Date).FirstOrDefault().Approved == 1)
												where temp.ExamMemberId == null || x.ExamScheduleLocation.ExamSchedule.Course.Certification.CertificationMembers.Where((CertificationMember y) => x.ExamScheduleRegistration.Date >= y.Date && x.ExamScheduleRegistration.Date <= y.Date.AddYears(y.Certification.Duration) && y.ExamMemberId == temp.ExamMemberId).Count() > 0
												select x).ToList();
		return ResponseJson("redirect", base.Url.Action("Detail"));
	}

	[AuthorizeUser(Type = "Member")]
	public ActionResult GetExamScoreSpecification(DetailPostViewModel temp)
	{
		string memberId = CurrMember().EmailIAI;
		List<ExamScheduleRegistrationDetail> registrations_1 = examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleRegistration.MemberId == memberId).Distinct().ToList();
		List<ExamScheduleRegistrationDetail> registrations_2 = registrations_1.Where((ExamScheduleRegistrationDetail x) => (temp.CertificationId == 0 || x.ExamScheduleLocation.ExamSchedule.Course.CertificationId == temp.CertificationId) && (temp.ExamMemberId == "0" || x.ExamScheduleLocation.ExamSchedule.Course.Certification.CertificationMembers.Where((CertificationMember y) => x.ExamScheduleRegistration.Date >= y.Date && x.ExamScheduleRegistration.Date <= y.Date.AddYears(y.Certification.Duration) && y.ExamMemberId == temp.ExamMemberId).Count() > 0) && (temp.PeriodId == 0 || x.ExamScheduleLocation.ExamSchedule.PeriodId == temp.PeriodId)).Distinct().ToList();
		DetailViewModel data = new DetailViewModel
		{
			Certifications = (from x in registrations_1.Select((ExamScheduleRegistrationDetail x) => x.ExamScheduleLocation.ExamSchedule.Course.Certification).Distinct()
							  select new Certification
							  {
								  Id = x.Id,
								  Name = x.Name
							  }).ToList(),
			CertificationMembers = (from x in registrations_2.SelectMany((ExamScheduleRegistrationDetail x) => x.ExamScheduleLocation.ExamSchedule.Course.Certification.CertificationMembers.Where((CertificationMember y) => y.MemberId == memberId && x.ExamScheduleRegistration.Date >= y.Date && x.ExamScheduleRegistration.Date <= y.Date.AddYears(y.Certification.Duration)).Distinct()).Distinct()
									select new CertificationMember
									{
										ExamMemberId = x.ExamMemberId
									}).ToList(),
			Periods = (from x in registrations_2.Select((ExamScheduleRegistrationDetail x) => x.ExamScheduleLocation.ExamSchedule.Period).Distinct()
					   select new Period
					   {
						   Id = x.Id,
						   Name = x.Name
					   }).ToList()
		};
		return ResponseJson("data", JsonSerialize(data));
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Tutor")]
	public async Task<ActionResult> Create(CreateViewModel data)
	{
		int USERID = CurrTutor().Id;
		if (data.ExamScheduleRegistrationId == 0)
		{
			return ResponseJson("error", "Ujian tidak ditemukan");
		}
		ExamScheduleRegistrationDetail detail = examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.Id == data.ExamScheduleRegistrationId).FirstOrDefault();
		if (detail == null)
		{
			return ResponseJson("error", "Ujian tidak ditemukan");
		}
		Member member = await memberWebService.GetMember(base.Request, detail.ExamScheduleRegistration.MemberId);
		IDictionary<int, SubmitScore> essayScores = data.EssayScores;
		IDictionary<int, SubmitScore> casesScores = data.CasesScores;
		if (essayScores != null)
		{
			foreach (KeyValuePair<int, SubmitScore> score2 in essayScores)
			{
				ExamCase c2 = examCaseRepository.Get((ExamCase x) => x.Id == score2.Key).FirstOrDefault();
				if (c2 == null)
				{
					return ResponseJson("error", "Soal ujian tidak ditemukan");
				}
				int examcaseid2 = c2.Id;
				string memberid2 = member.Id;
				if (examScoreRepository.Get((ExamScore x) => x.ExamCaseId == examcaseid2 && x.MemberId == memberid2 && x.CorrectorId == USERID).Count() > 0)
				{
					ExamScore temp2 = examScoreRepository.Get((ExamScore x) => x.ExamCaseId == examcaseid2 && x.MemberId == memberid2 && x.CorrectorId == USERID).FirstOrDefault();
					temp2.Score = ((score2.Value.Score >= 0) ? score2.Value.Score : 0);
					temp2.Notes = score2.Value.Notes;
					examScoreRepository.Update(temp2);
				}
				else
				{
					ExamScore newScore2 = new ExamScore();
					newScore2.ExamCaseId = c2.Id;
					newScore2.Score = ((score2.Value.Score >= 0) ? score2.Value.Score : 0);
					newScore2.Notes = score2.Value.Notes;
					newScore2.MemberId = member.Id;
					newScore2.CorrectorId = USERID;
					newScore2.Date = DateTime.Now;
					examScoreRepository.Add(newScore2);
				}
			}
		}
		if (casesScores != null)
		{
			foreach (KeyValuePair<int, SubmitScore> score in casesScores)
			{
				ExamCase c = examCaseRepository.Get((ExamCase x) => x.Id == score.Key).FirstOrDefault();
				if (c == null)
				{
					return ResponseJson("error", "Soal ujian tidak ditemukan");
				}
				int examcaseid = c.Id;
				string memberid = member.Id;
				if (examScoreRepository.Get((ExamScore x) => x.ExamCaseId == examcaseid && x.MemberId == memberid && x.CorrectorId == USERID).Count() > 0)
				{
					ExamScore temp = examScoreRepository.Get((ExamScore x) => x.ExamCaseId == examcaseid && x.MemberId == memberid && x.CorrectorId == USERID).FirstOrDefault();
					temp.Score = ((score.Value.Score >= 0) ? score.Value.Score : 0);
					temp.Notes = score.Value.Notes;
					examScoreRepository.Update(temp);
				}
				else
				{
					ExamScore newScore = new ExamScore();
					newScore.ExamCaseId = c.Id;
					newScore.Score = ((score.Value.Score >= 0) ? score.Value.Score : 0);
					newScore.Notes = score.Value.Notes;
					newScore.MemberId = member.Id;
					newScore.CorrectorId = USERID;
					newScore.Date = DateTime.Now;
					examScoreRepository.Add(newScore);
				}
			}
		}
		return ResponseJson("successAndRedirect", "Nilai berhasil disimpan", base.Url.Action("Detail", "Marking"));
	}

	[AuthorizeUser(Type = "Admin")]
	public async Task<ActionResult> Yudisium()
	{
		YudisiumViewModel data = new YudisiumViewModel
		{
			Certifications = certificationRepository.Get(),
			Request = base.Request,
			Statuses = new Dictionary<int, string>
			{
				{
					1,
					Enums.ApprovalStatus.Diterima.ToString()
				},
				{
					-1,
					Enums.ApprovalStatus.Ditolak.ToString()
				},
				{
					3,
					Enums.ApprovalStatus.Belum_Diverifikasi.ToString().Replace("_", " ")
				}
			}
		};
		if (base.Session[Key.YUDISIUM] != null)
		{
			data.ExamScheduleRegistrationDetails = (List<ExamScheduleRegistrationDetail>)base.Session[Key.YUDISIUM];
			SearchYudisiumViewModel t = (SearchYudisiumViewModel)base.Session[Key.YUDISIUM_SEARCH];
			base.TempData["Certification"] = t.CertificationId;
			base.TempData["Status"] = t.StatusId;
			base.Session[Key.YUDISIUM] = null;
			base.Session[Key.YUDISIUM_SEARCH] = null;
			data.Members = new List<Member>();
			foreach (ExamScheduleRegistrationDetail item in data.ExamScheduleRegistrationDetails.ToList())
			{
				List<Member> members = data.Members;
				members.Add(await data.GetMemberIn(item.ExamScheduleRegistration.MemberId));
			}
		}
		return View(data);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Admin")]
	public async Task<ActionResult> Yudisium(YudisiumPostViewModel temp)
	{
		Yudisium y = new Yudisium
		{
			Approved = temp.Status,
			Date = DateTime.Now,
			UserId = CurrAdmin().Id
		};
		foreach (KeyValuePair<int, bool> item in temp.Ids.Where((KeyValuePair<int, bool> x) => x.Value))
		{
			ExamScheduleRegistrationDetail c = examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.Id == item.Key).FirstOrDefault();
			y.ExamScheduleRegistrationDetails.Add(c);
			CaseSetting caseSetting = (from x in caseSettingRepository.Get((CaseSetting x) => x.CourseId == c.ExamScheduleLocation.ExamSchedule.CourseId)
									   orderby x.Id
									   select x).LastOrDefault();
			if (caseSetting != null)
			{
				caseSetting.UsedUntil = DateTime.Now;
				caseSettingRepository.Update(caseSetting);
			}
		}
		yudisiumRepository.Add(y);
		if (y.Approved == 1)
		{
			Email e = emailRepository.Find(1010).Clone();
			string content_ori = e.Content;
			_ = e.Content;
			foreach (ExamScheduleRegistrationDetail item2 in y.ExamScheduleRegistrationDetails.ToList())
			{
				string content6 = content_ori;
				content6 = content6.Replace("{SERTIFIKASI}", item2.ExamScheduleLocation.ExamSchedule.Course.Certification.Name.ToLower());
				content6 = content6.Replace("{SUBJEKUJIAN}", item2.ExamScheduleLocation.ExamSchedule.Course.Name.ToLower());
				content6 = content6.Replace("{PERIODE}", item2.ExamScheduleLocation.ExamSchedule.Period.Name + " (" + item2.ExamScheduleLocation.ExamSchedule.Period.StartDate.ToGeneralDate() + " - " + item2.ExamScheduleLocation.ExamSchedule.Period.EndDate.ToGeneralDate() + ")");
				content6 = content6.Replace("{HASIL}", (item2.ExamResults.LastOrDefault() == null) ? "Tidak Diketahui" : ((item2.ExamResults.LastOrDefault().IsPass == 1) ? "Lulus" : "Tidak Lulus"));
				Member member = await memberWebService.GetMember(base.Request, item2.ExamScheduleRegistration.MemberId);
				content6 = content6.Replace("{PESERTA}", (member == null) ? item2.ExamScheduleRegistration.MemberId : member.Name);
				Notification i = new Notification
				{
					From = ((CurrAdmin().Id == 0) ? CurrAdmin().EmailIAI : CurrAdmin().Id.ToString()),
					To = item2.ExamScheduleRegistration.MemberId.ToString(),
					Subject = "Hasil Ujian",
					SendOn = DateTime.Now,
					Content = content6
				};
				notificationRepository.Add(i);
				e.Content = content6;
				SendEmail(item2.ExamScheduleRegistration.MemberId.ToString(), e);
			}
		}
		return ResponseJson("successAndRedirect", "Yudisium hasil ujian telah disimpan", base.Url.Action("Yudisium"));
	}

	[AuthorizeUser(Type = "Admin")]
	public void SendEmail(string to, Email e)
	{
		if (to != null && to != "")
		{
			e.Send(to);
		}
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Admin")]
	public ActionResult SearchYudisium(SearchYudisiumViewModel temp)
	{
		base.Session[Key.YUDISIUM_SEARCH] = temp;
		base.Session[Key.YUDISIUM] = examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => ((temp.CertificationId == 0) ? true : (x.ExamScheduleLocation.ExamSchedule.Course.CertificationId == temp.CertificationId)) && ((temp.StatusId == 0) ? true : ((temp.StatusId == 3) ? (x.Yudisiums.Count() == 0) : (x.Yudisiums.Count() > 0 && x.Yudisiums.Where((Yudisium z) => z.Approved == temp.StatusId).Count() > 0))) && x.ExamResultVerificationDetails.Count() > 0 && (from y in x.ExamResultVerificationDetails
																																																																																																																													 select y.ExamResultVerification into y
																																																																																																																													 orderby y.Date descending
																																																																																																																													 select y).FirstOrDefault().Approved == 1).ToList();
		return RedirectToAction("Yudisium");
	}

	[AuthorizeUser(Type = "Member")]
	public string GetScore(int scheduleId, string memberId)
	{
		ExamResult examResult = (from x in examResultRepository.Get((ExamResult x) => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId)
								 orderby x.Id
								 select x).LastOrDefault();
		if (examResult == null)
		{
			return "N/A";
		}
		return examResult.TotalScore.ToString();
	}

	[AuthorizeUser(Type = "Member")]
	public string IsPass(int scheduleId, string memberId)
	{
		ExamResult examResult = (from x in examResultRepository.Get((ExamResult x) => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId)
								 orderby x.Id
								 select x).LastOrDefault();
		if (examResult == null)
		{
			return "N/A";
		}
		if (examResult.IsPass != 1)
		{
			return "Belum Lulus";
		}
		return "Lulus";
	}

	[AuthorizeUser(Type = "Admin")]
	public async Task<ActionResult> Approval()
	{
		if (base.Request.QueryString["action"] == null)
		{
			base.Session[Key.APPROVAL_SEARCH] = null;
		}
		int page = 0;
		int.TryParse(base.Request.QueryString["page"], out page);
		ApprovalViewModel data = new ApprovalViewModel
		{
			Certifications = certificationRepository.Get(),
			Periods = new List<Period>(),
			Locations = regionRepository.GetLocations((Location x) => true),
			Statuses = new Dictionary<int, string>
			{
				{
					1,
					Enums.ApprovalStatus.Diterima.ToString()
				},
				{
					-1,
					Enums.ApprovalStatus.Ditolak.ToString()
				},
				{
					3,
					Enums.ApprovalStatus.Belum_Diverifikasi.ToString().Replace("_", " ")
				}
			},
			Courses = new List<Course>(),
			Request = base.Request
		};
		SearchApprovalViewModel temp;
		if ((temp = (SearchApprovalViewModel)base.Session[Key.APPROVAL_SEARCH]) != null)
		{
			IEnumerable<ExamScheduleRegistrationDetail> details = examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => ((temp.CertificationId == 0) ? true : (x.ExamScheduleLocation.ExamSchedule.Course.CertificationId == temp.CertificationId)) && ((temp.CourseId == 0) ? true : (x.ExamScheduleLocation.ExamSchedule.CourseId == temp.CourseId)) && ((!temp.StartExamDate.HasValue) ? true : (x.ExamScheduleLocation.ExamSchedule.ExamDate >= temp.StartExamDate.Value)) && ((!temp.EndExamDate.HasValue) ? true : (x.ExamScheduleLocation.ExamSchedule.ExamDate <= temp.EndExamDate.Value)) && ((temp.PeriodId == 0) ? true : (x.ExamScheduleLocation.ExamSchedule.PeriodId == temp.PeriodId)) && ((temp.LocationId == 0) ? true : (x.ExamScheduleLocation.LocationId == temp.LocationId)) && ((!temp.ExamDate.HasValue) ? true : (x.ExamScheduleLocation.ExamSchedule.ExamDate == temp.ExamDate.Value)) && ((!temp.StartTime.HasValue) ? true : (x.ExamScheduleLocation.ExamSchedule.StartTime == temp.StartTime.Value)) && ((temp.StatusId == 0) ? true : ((temp.StatusId == 3) ? (x.ExamResultVerificationDetails.Count() == 0) : (x.ExamResultVerificationDetails.Count() > 0 && x.ExamResultVerificationDetails.Where((ExamResultVerificationDetail z) => z.ExamResultVerification.Approved == temp.StatusId).Count() > 0))) && x.ExamResults.Count() > 0);
			base.TempData["Certification"] = temp.CertificationId;
			base.TempData["Period"] = temp.PeriodId;
			base.TempData["Status"] = temp.StatusId;
			base.TempData["Location"] = temp.LocationId;
			base.TempData["ExamDate"] = temp.ExamDate;
			base.TempData["StartTime"] = temp.StartTime;
			base.TempData["Course"] = temp.CourseId;
			base.TempData["StartExamDate"] = temp.StartExamDate;
			base.TempData["EndExamDate"] = temp.EndExamDate;
			data.Courses = ((temp.CertificationId == 0) ? new List<Course>() : courseRepository.Get((Course x) => x.CertificationId == temp.CertificationId));
			data.CurrentPage = page;
			data.TotalCount = details.Count();
			data.ExamScheduleRegistrationDetails = details.Skip(page * 50).Take(50).ToList();
			data.Members = new List<Member>();
			data.ChoiceScore = new Dictionary<int, string>();
			data.EssayScore = new Dictionary<int, string>();
			data.CasesScore = new Dictionary<int, string>();
			List<Task> actions = new List<Task>();
			List<Task> choiceScore = new List<Task>();
			List<Task> essayScore = new List<Task>();
			List<Task> casesScore = new List<Task>();
			int count = data.ExamScheduleRegistrationDetails.Count();
			int i = 0;
			int j = 0;
			while (i < count)
			{
				ExamScheduleRegistrationDetail item = data.ExamScheduleRegistrationDetails.ElementAt(i);
				actions.Add(data.GetMemberIn(item.ExamScheduleRegistration.MemberId));
				choiceScore.Add(data.AddChoiceScore(item.Id, item.ExamScheduleLocation.ExamScheduleId, item.ExamScheduleRegistration.MemberId, 108));
				essayScore.Add(data.AddEssayScore(item.Id, item.ExamScheduleLocation.ExamScheduleId, item.ExamScheduleRegistration.MemberId, 109));
				casesScore.Add(data.AddCasesScore(item.Id, item.ExamScheduleLocation.ExamScheduleId, item.ExamScheduleRegistration.MemberId, 110));
				i++;
				j++;
			}
			await Task.WhenAll(actions.ToArray());
			await Task.WhenAll(choiceScore.ToArray());
			await Task.WhenAll(essayScore.ToArray());
			await Task.WhenAll(casesScore.ToArray());
		}
		return View(data);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Admin")]
	public ActionResult SearchApproval(SearchApprovalViewModel temp)
	{
		base.Session[Key.APPROVAL_SEARCH] = temp;
		return Redirect("/ExamScore/Approval?action=search");
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Admin")]
	public ActionResult Approval(ApprovalPostViewModel temp)
	{
		ExamResultVerification y = new ExamResultVerification
		{
			Approved = temp.Status,
			Date = DateTime.Now,
			UserId = CurrAdmin().Id
		};
		foreach (KeyValuePair<int, bool> item in temp.Ids.Where((KeyValuePair<int, bool> x) => x.Value))
		{
			ExamResultVerificationDetail c = new ExamResultVerificationDetail
			{
				ExamScheduleRegistrationDetailId = item.Key
			};
			y.ExamResultVerificationDetails.Add(c);
		}
		examScoreRepository.AddVerification(y);
		return ResponseJson("successAndRedirect", "Persetujuan hasil ujian telah disimpan", base.Url.Action("Approval"));
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Admin")]
	public ActionResult GetDetailScore(string scheduleId, string memberId)
	{
		string[] tempId = scheduleId.Split('#');
		int examScheduleId = int.Parse(tempId[0]);
		int correctorId = int.Parse(tempId[1]);
		int courseId = examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleLocation.ExamScheduleId == examScheduleId).FirstOrDefault().ExamScheduleLocation.ExamSchedule.CourseId;
		ExamCase tempExamCase = examCaseRepository.Get((ExamCase x) => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == examScheduleId && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId).FirstOrDefault();
		List<CaseSettingDetail> caseSettings = (from x in caseSettingRepository.Get((CaseSetting x) => x.CourseId == courseId)
												where (x.ValidTo.HasValue && tempExamCase != null && x.ValidTo > tempExamCase.GeneratedAt) || !x.ValidTo.HasValue
												orderby x.Id
												select x).FirstOrDefault().CaseSettingDetails.ToList();
		float totalDuration = caseSettings.Sum((CaseSettingDetail x) => x.Duration);
		List<object> data = new List<object>();
		foreach (CaseType it in (from x in caseSettings.Select((CaseSettingDetail x) => x.CaseType).Distinct()
								 orderby x.Name
								 select x).ToList())
		{
			float total = 0f;
			List<ExamCase> examCases = examCaseRepository.Get((ExamCase x) => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == examScheduleId && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId && x.Case.CaseMakerDetail.CaseMaking.CaseTypeId == it.Id).ToList();
			float duration = caseSettings.Where((CaseSettingDetail x) => x.CaseTypeId == it.Id).FirstOrDefault().Duration;
			foreach (ExamCase item in examCases)
			{
				if (item.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "pilihan ganda")
				{
					total += (float)((item.ExamAnswers.Where((ExamAnswer x) => x.MemberId == memberId).Count() > 0) ? ((item.Case.CaseChoiceId == item.ExamAnswers.Where((ExamAnswer x) => x.MemberId == memberId).LastOrDefault().AnswerChoiceId) ? 100 : 0) : 0);
					continue;
				}
				int id = item.Id;
				if (examScoreRepository.Get((ExamScore x) => x.ExamCaseId == id && x.MemberId == memberId && x.CorrectorId == correctorId).Count() <= 0)
				{
					return ResponseJson("error", "Nilai belum selesai di koreksi");
				}
				total += (float)((examScoreRepository.Get((ExamScore x) => x.MemberId == memberId && x.CorrectorId == correctorId && x.ExamCaseId == id).Count() > 0) ? (from x in examScoreRepository.Get((ExamScore x) => x.MemberId == memberId && x.CorrectorId == correctorId && x.ExamCaseId == id)
																																										 orderby x.Date
																																										 select x).FirstOrDefault().Score : 0);
			}
			data.Add(new
			{
				CaseType = it.Name,
				Score = total / (float)examCases.Count(),
				Weight = duration / totalDuration
			});
		}
		return ResponseJson("success", JsonSerialize(data));
	}
}
