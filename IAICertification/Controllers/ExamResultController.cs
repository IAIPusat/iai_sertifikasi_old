// IAICertification, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null
// IAICertification.Controllers.ExamResultController
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using IAICertification.ActionFilters;
using IAICertification.Controllers;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.ExamResult;

public class ExamResultController : BaseController
{
	private ExamScheduleRegistrationRepository examScheduleRegistrationRepository;

	private ExamCaseRepository examCaseRepository;

	private CaseSettingRepository caseSettingRepository;

	private ExamScoreRepository examScoreRepository;

	private ExamScheduleRepository examScheduleRepository;

	private ExamCorrectorRepository examCorrectorRepository;

	private ExamResultRepository examResultRepository;

	public ExamResultController()
	{
		examScheduleRegistrationRepository = ExamScheduleRegistrationRepository.GetInstance();
		examCaseRepository = ExamCaseRepository.GetInstance();
		caseSettingRepository = CaseSettingRepository.GetInstance();
		examScoreRepository = ExamScoreRepository.GetInstance();
		examScheduleRepository = ExamScheduleRepository.GetInstance();
		examCorrectorRepository = ExamCorrectorRepository.GetInstance();
		examResultRepository = ExamResultRepository.GetInstance();
	}

	[AuthorizeUser(Type = "Admin")]
	public ActionResult Index()
	{
		return View();
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Admin")]
	public ActionResult Index(IndexPostViewModel data)
	{
		if (data.StartDate.HasValue && data.EndDate.HasValue)
		{
			List<ExamScheduleRegistrationDetail> details = examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleLocation.ExamSchedule.ExamDate >= data.StartDate && x.ExamScheduleLocation.ExamSchedule.ExamDate <= data.EndDate).ToList();
			int size = details.Count();
			Task[] actions = new Task[50];
			Task.Run(delegate
			{
				int num = 0;
				int num2 = 0;
				while (num < size)
				{
					ExamScheduleRegistrationDetail detail = details[num];
					int examScheduleId = detail.ExamScheduleLocation.ExamScheduleId;
					string memberId = detail.ExamScheduleRegistration.MemberId;
					actions[num2] = Task.Run(delegate
					{
						int score = GetScore(examScheduleId, memberId);
						bool flag = IsPass(examScheduleId, memberId, score);
						if (score > -1)
						{
							ExamResult entity = new ExamResult
							{
								ExamScheduleRegistrationDetailId = detail.Id,
								IsPass = (flag ? 1 : 0),
								TotalScore = score,
								TransferDate = DateTime.Now
							};
							DatabaseRepository databaseRepository = new DatabaseRepository();
							databaseRepository.ExamResults.Add(entity);
							databaseRepository.SaveChanges();
						}
					});
					if (num2 == 49)
					{
						Task.WaitAll(actions);
						num2 = 0;
					}
					num++;
					num2++;
				}
				Task.WaitAll(actions);
			});
		}
		return ResponseJson("success", "Nilai akhir dan status kelulusan sedang dalam proses transfer");
	}

	[AuthorizeUser(Type = "Admin")]
	public int GetScore(int scheduleId, string memberId)
	{
		DatabaseRepository db = new DatabaseRepository();
		ExamSchedule examSchedule = db.ExamSchedules.Find(scheduleId);
		int maxScore = 0;
		List<User> users = new List<User>();
		users.Add(new User
		{
			Id = -1
		});
		List<ExamCorrector> examCorrectors = db.ExamCorrectors.Where((ExamCorrector x) => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId).ToList();
		List<ExamCase> tempExamCases = db.ExamCases.Where((ExamCase x) => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId).ToList();
		ExamCorrector temp = examCorrectors.LastOrDefault();
		List<User> correctors = ((examCorrectors.Count() == (from x in examSchedule.Course.CourseHistories
															 where (x.ValidTo.HasValue && temp != null && x.ValidTo > temp.GeneratedAt) || !x.ValidTo.HasValue
															 orderby x.Id
															 select x).FirstOrDefault().CorrectorCount) ? examCorrectors.Select((ExamCorrector x) => x.User).Distinct().ToList() : new List<User>());
		List<User> usedCorrectors = ((tempExamCases.Where((ExamCase x) => x.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "pilihan ganda").Count() != tempExamCases.Count()) ? correctors : users.ToList());
		if (usedCorrectors.Count() <= 0)
		{
			return -1;
		}
		foreach (User i in usedCorrectors)
		{
			int courseId = db.ExamScheduleRegistrationDetails.Where((ExamScheduleRegistrationDetail x) => x.ExamScheduleLocation.ExamScheduleId == scheduleId).FirstOrDefault().ExamScheduleLocation.ExamSchedule.CourseId;
			ExamCase tempExamCase = db.ExamCases.Where((ExamCase x) => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId).FirstOrDefault();
			List<CaseSettingDetail> caseSettings = (from x in db.CaseSettings.Where((CaseSetting x) => x.CourseId == courseId).ToList()
													where (x.ValidTo.HasValue && tempExamCase != null && x.ValidTo > tempExamCase.GeneratedAt) || !x.ValidTo.HasValue
													orderby x.Id
													select x).FirstOrDefault().CaseSettingDetails.ToList();
			float totalDuration = caseSettings.Sum((CaseSettingDetail x) => x.Duration);
			float score = 0f;
			foreach (CaseType it in caseSettings.Select((CaseSettingDetail x) => x.CaseType).Distinct().ToList())
			{
				float total = 0f;
				List<ExamCase> examCases = db.ExamCases.Where((ExamCase x) => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId && x.Case.CaseMakerDetail.CaseMaking.CaseTypeId == it.Id).ToList();
				float duration = caseSettings.Where((CaseSettingDetail x) => x.CaseTypeId == it.Id).FirstOrDefault().Duration;
				foreach (ExamCase item in examCases)
				{
					if (item.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "pilihan ganda")
					{
						total += (float)((item.ExamAnswers.Where((ExamAnswer x) => x.MemberId == memberId).Count() > 0) ? ((item.Case.CaseChoiceId == item.ExamAnswers.Where((ExamAnswer x) => x.MemberId == memberId).LastOrDefault().AnswerChoiceId) ? 100 : 0) : 0);
					}
					else if (i.Id > -1)
					{
						int id = item.Id;
						int userid = i.Id;
						if (db.ExamScores.Where((ExamScore x) => x.ExamCaseId == id && x.MemberId == memberId && x.CorrectorId == userid).Count() <= 0)
						{
							return -1;
						}
						total += (float)((db.ExamScores.Where((ExamScore x) => x.MemberId == memberId && x.ExamCaseId == id && x.CorrectorId == userid).Count() > 0) ? (from x in db.ExamScores
																																										where x.MemberId == memberId && x.ExamCaseId == id && x.CorrectorId == userid
																																										orderby x.Date
																																										select x).ToList().LastOrDefault().Score : 0);
					}
				}
				score += total / (float)examCases.Count() * (duration / totalDuration);
			}
			maxScore = ((maxScore < (int)Math.Ceiling(score)) ? ((int)Math.Ceiling(score)) : maxScore);
		}
		return maxScore;
	}

	[AuthorizeUser(Type = "Admin")]
	public bool IsPass(int scheduleId, string memberId, int score)
	{
		DatabaseRepository db = new DatabaseRepository();
		int courseId = db.ExamScheduleRegistrationDetails.Where((ExamScheduleRegistrationDetail x) => x.ExamScheduleLocation.ExamScheduleId == scheduleId).FirstOrDefault().ExamScheduleLocation.ExamSchedule.CourseId;
		ExamCase tempExamCase = db.ExamCases.Where((ExamCase x) => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId).FirstOrDefault();
		CaseSetting caseSetting = (from x in db.CaseSettings.Where((CaseSetting x) => x.CourseId == courseId).ToList()
								   where (x.UsedUntil.HasValue && tempExamCase != null && x.UsedUntil > tempExamCase.GeneratedAt) || !x.ValidTo.HasValue
								   orderby x.UsedUntil, x.Id
								   select x).LastOrDefault();
		int pass = caseSetting.PassingGrade;
		return pass <= score;
	}
}
