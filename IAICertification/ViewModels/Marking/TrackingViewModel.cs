using System;
using System.Collections.Generic;
using System.Linq;
using IAICertification.Models;
using IAICertification.Repositories;

namespace IAICertification.ViewModels.Marking
{

	public class TrackingViewModel
	{
		private CourseRepository courseRepository;

		private ExamCorrectorRepository examCorrectorRepository;

		private ExamScheduleRegistrationRepository examScheduleRegistrationRepository;

		private CaseSettingRepository caseSettingRepository;

		private ExamCaseRepository examCaseRepository;

		private ExamScoreRepository examScoreRepository;

		public List<IAICertification.Models.Certification> Certifications { get; set; }

		public Dictionary<int, string> Statuses { get; set; }

		public List<IAICertification.Models.ExamSchedule> ExamSchedules { get; set; }

		public TrackingViewModel()
		{
			courseRepository = CourseRepository.GetInstance();
			examCorrectorRepository = ExamCorrectorRepository.GetInstance();
			examScheduleRegistrationRepository = ExamScheduleRegistrationRepository.GetInstance();
			caseSettingRepository = CaseSettingRepository.GetInstance();
			examCaseRepository = ExamCaseRepository.GetInstance();
			examScoreRepository = ExamScoreRepository.GetInstance();
		}

		public int GetMemberCorrector(int examScheduleId, int courseId)
		{
			ExamCorrector examCorrector = examCorrectorRepository.Get((ExamCorrector x) => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == examScheduleId).LastOrDefault();
			return (from x in courseRepository.Find(courseId).CourseHistories
					where (x.ValidTo.HasValue && examCorrector != null && examCorrector.GeneratedAt < x.ValidTo) || !x.ValidTo.HasValue
					orderby x.Id
					select x).FirstOrDefault().CorrectorCount.Value;
		}

		public int GetScheduleStatus(IAICertification.Models.ExamSchedule schedule)
		{
			return GetMemberCorrector(schedule.Id, schedule.CourseId);
		}

		public string GetMarkingStatus(int scheduleId)
		{
			List<ExamCorrector> correctorList = examCorrectorRepository.Get((ExamCorrector x) => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId);
			if (correctorList.Count <= 0)
			{
				return "Belum Generate Korektor";
			}
			List<int> detailIds = correctorList.Select(x => x.ExamScheduleRegistrationDetailId).Distinct().ToList();
			int courseId = correctorList.First().ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.CourseId;
			HashSet<string> memberIds = new HashSet<string>(correctorList.Select(x => x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId));
			List<ExamCase> cases = examCaseRepository.Get(x => x.ExamScheduleRegistrationDetailId.HasValue && detailIds.Contains(x.ExamScheduleRegistrationDetailId.Value));
			if (cases.Count == 0) return "Belum Selesai";
			DateTime generatedAt = cases.Where(x => x.GeneratedAt.HasValue).Select(x => x.GeneratedAt.Value).DefaultIfEmpty(DateTime.MinValue).Min();
			IAICertification.Models.CaseSetting setting = caseSettingRepository.Get(x => x.CourseId == courseId)
				.Where(x => !x.ValidTo.HasValue || x.ValidTo > generatedAt).OrderBy(x => x.Id).FirstOrDefault();
			if (setting == null) return "Belum Selesai";
			List<short> essayTypeIds = setting.CaseSettingDetails
				.Where(x => x.CaseType.Name.ToLower() != "pilihan ganda")
				.Select(x => x.CaseTypeId).ToList();
			HashSet<int> essayCaseIds = new HashSet<int>(cases
				.Where(c => essayTypeIds.Contains(c.Case.CaseMakerDetail.CaseMaking.CaseTypeId))
				.Select(c => c.Id));
			if (essayCaseIds.Count == 0) return "Selesai";
			List<IAICertification.Models.ExamScore> scores = examScoreRepository.Get(x => essayCaseIds.Contains(x.ExamCaseId) && memberIds.Contains(x.MemberId));
			foreach (ExamCorrector corrector in correctorList)
			{
				string memberId = corrector.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId;
				if (cases.Any(c => essayCaseIds.Contains(c.Id) && c.ExamScheduleRegistrationDetailId == corrector.ExamScheduleRegistrationDetailId && !scores.Any(s => s.ExamCaseId == c.Id && s.MemberId == memberId && s.CorrectorId == corrector.CorrectorId)))
					return "Belum Selesai";
			}
			return "Selesai";
		}

		public int GetScoreByCorrector(int scheduleId, string memberId, int userId)
		{
			int courseId = examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleLocation.ExamScheduleId == scheduleId).FirstOrDefault().ExamScheduleLocation.ExamSchedule.CourseId;
			ExamCase tempExamCase = examCaseRepository.Get((ExamCase x) => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId).FirstOrDefault();
			List<CaseSettingDetail> caseSettings = (from x in caseSettingRepository.Get((IAICertification.Models.CaseSetting x) => x.CourseId == courseId)
													where (x.ValidTo.HasValue && tempExamCase != null && x.ValidTo > tempExamCase.GeneratedAt) || !x.ValidTo.HasValue
													orderby x.Id
													select x).FirstOrDefault().CaseSettingDetails.ToList();
			float totalDuration = caseSettings.Sum((CaseSettingDetail x) => x.Duration);
			float score = 0f;
			foreach (CaseType it in caseSettings.Select((CaseSettingDetail x) => x.CaseType).Distinct().ToList())
			{
				float total = 0f;
				List<ExamCase> examCases = examCaseRepository.Get((ExamCase x) => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId && x.Case.CaseMakerDetail.CaseMaking.CaseTypeId == it.Id).ToList();
				float duration = caseSettings.Where((CaseSettingDetail x) => x.CaseTypeId == it.Id).FirstOrDefault().Duration;
				foreach (ExamCase item in examCases)
				{
					if (item.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "pilihan ganda")
					{
						total += (float)((item.ExamAnswers.Where((ExamAnswer x) => x.MemberId == memberId).Count() > 0) ? ((item.Case.CaseChoiceId == item.ExamAnswers.Where((ExamAnswer x) => x.MemberId == memberId).LastOrDefault().AnswerChoiceId) ? 100 : 0) : 0);
						continue;
					}
					int id = item.Id;
					if (examScoreRepository.Get((IAICertification.Models.ExamScore x) => x.ExamCaseId == id && x.MemberId == memberId && x.CorrectorId == userId).Count() <= 0)
					{
						return -1;
					}
					total += (float)((examScoreRepository.Get((IAICertification.Models.ExamScore x) => x.MemberId == memberId && x.ExamCaseId == id && x.CorrectorId == userId).Count() > 0) ? (from x in examScoreRepository.Get((IAICertification.Models.ExamScore x) => x.MemberId == memberId && x.ExamCaseId == id && x.CorrectorId == userId)
																																																orderby x.Date
																																																select x).FirstOrDefault().Score : 0);
				}
				score += total / (float)examCases.Count() * (duration / totalDuration);
			}
			return (int)Math.Ceiling(score);
		}
	}
}
