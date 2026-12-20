using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using IAICertification.Models;
using IAICertification.Repositories;

namespace IAICertification.ViewModels.ExamSchedule
{

	public class IndexViewModel
	{
		private CaseSettingRepository caseSettingRepository;

		private ExamScheduleRepository examScheduleRepository;

		public List<IAICertification.Models.ExamSchedule> ExamSchedules { get; set; }

		public List<IAICertification.Models.Certification> Certifications { get; set; }

		[Required]
		public Dictionary<int, bool> Ids { get; set; }

		public IndexViewModel()
		{
			caseSettingRepository = CaseSettingRepository.GetInstance();
			examScheduleRepository = ExamScheduleRepository.GetInstance();
		}

		public bool IsNeedSynchronize(int examScheduleId)
		{
			IAICertification.Models.ExamSchedule examSchedule = examScheduleRepository.Find(examScheduleId);
			ExamCase tempExamCase = (from x in examSchedule.ExamScheduleLocations.SelectMany((ExamScheduleLocation x) => x.ExamScheduleRegistrationDetails).SelectMany((ExamScheduleRegistrationDetail x) => x.ExamCases)
									 orderby x.GeneratedAt
									 select x).LastOrDefault();
			IAICertification.Models.CaseSetting caseSetting = (from x in caseSettingRepository.Get((IAICertification.Models.CaseSetting x) => x.CourseId == examSchedule.CourseId)
															   where (x.ValidTo.HasValue && tempExamCase != null && x.ValidTo > tempExamCase.GeneratedAt) || !x.ValidTo.HasValue
															   orderby x.Id
															   select x).FirstOrDefault();
			if ((examSchedule.ExamDate.Add(examSchedule.StartTime) > DateTime.Now && examSchedule.ExamScheduleLocations.SelectMany((ExamScheduleLocation x) => x.ExamScheduleRegistrationDetails.Where((ExamScheduleRegistrationDetail y) => y.ExamScheduleVerifications.Count() > 0 && y.ExamScheduleVerifications.LastOrDefault().Approved == 1)).Sum((ExamScheduleRegistrationDetail x) => x.ExamCases.Count()) <= 0 && examSchedule.ExamScheduleLocations.Sum((ExamScheduleLocation x) => x.ExamScheduleRegistrationDetails.Where((ExamScheduleRegistrationDetail y) => y.ExamScheduleVerifications.Count() > 0 && y.ExamScheduleVerifications.LastOrDefault().Approved == 1).Count()) > 0) || caseSetting == null)
			{
				return true;
			}
			foreach (ExamScheduleRegistrationDetail item in examSchedule.ExamScheduleLocations.SelectMany((ExamScheduleLocation x) => x.ExamScheduleRegistrationDetails.Where((ExamScheduleRegistrationDetail y) => y.ExamScheduleVerifications.Count() > 0 && y.ExamScheduleVerifications.LastOrDefault().Approved == 1)).ToList())
			{
				if (item.ExamCases.Count() <= 0)
				{
					return true;
				}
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
			}
			return false;
		}

		public HashSet<int> GetNeedSynchronizeIds(List<int> examScheduleIds)
		{
			if (examScheduleIds == null || examScheduleIds.Count == 0)
				return new HashSet<int>();

			var db = DatabaseRepository.GetInstance();
			var schedules = db.ExamSchedules.AsNoTracking()
				.Where(x => examScheduleIds.Contains(x.Id))
				.Select(x => new { x.Id, x.CourseId, x.ExamDate, x.StartTime })
				.ToList();
			var courseIds = schedules.Select(x => x.CourseId).Distinct().ToList();
			var detailRows = db.ExamScheduleRegistrationDetails.AsNoTracking()
				.Where(x => examScheduleIds.Contains(x.ExamScheduleLocation.ExamScheduleId))
				.Select(x => new
				{
					ScheduleId = x.ExamScheduleLocation.ExamScheduleId,
					DetailId = x.Id,
					Approved = x.ExamScheduleVerifications.OrderByDescending(v => v.Id).Select(v => (int?)v.Approved).FirstOrDefault(),
					ExamCaseCount = x.ExamCases.Count(),
					LatestGeneratedAt = x.ExamCases.OrderByDescending(c => c.GeneratedAt).Select(c => c.GeneratedAt).FirstOrDefault(),
					CaseTypes = x.ExamCases.Select(c => c.Case.CaseDifficultyId + ":" + c.Case.CaseMakerDetail.CaseMaking.CaseTypeId)
				}).ToList();
			var caseSettings = db.CaseSettings.AsNoTracking()
				.Where(x => courseIds.Contains(x.CourseId))
				.Select(x => new
				{
					x.Id,
					x.CourseId,
					x.ValidTo,
					Details = x.CaseSettingDetails.Select(d => new
					{
						d.CaseTypeId,
						Difficulties = d.CaseSettingDetailDifficulties.Select(q => new { q.CaseDifficultyId, q.CaseCount })
					})
				}).ToList();

			var result = new HashSet<int>();
			foreach (var schedule in schedules)
			{
				var rows = detailRows.Where(x => x.ScheduleId == schedule.Id).ToList();
				var approved = rows.Where(x => x.Approved == 1).ToList();
				var latestExamCase = rows.Where(x => x.LatestGeneratedAt.HasValue)
					.OrderByDescending(x => x.LatestGeneratedAt).Select(x => x.LatestGeneratedAt).FirstOrDefault();
				var caseSetting = caseSettings.Where(x => x.CourseId == schedule.CourseId)
					.Where(x => (!x.ValidTo.HasValue) || (latestExamCase.HasValue && x.ValidTo > latestExamCase))
					.OrderBy(x => x.Id).FirstOrDefault();

				bool needsSync = (schedule.ExamDate.Add(schedule.StartTime) > DateTime.Now &&
					approved.Sum(x => x.ExamCaseCount) <= 0 && approved.Count > 0) || caseSetting == null;
				if (!needsSync)
				{
					foreach (var detail in approved)
					{
						if (detail.ExamCaseCount <= 0)
						{
							needsSync = true;
							break;
						}
						foreach (var settingDetail in caseSetting.Details)
						foreach (var difficulty in settingDetail.Difficulties)
						{
							string caseTypeKey = difficulty.CaseDifficultyId + ":" + settingDetail.CaseTypeId;
							int count = detail.CaseTypes.Count(c => c == caseTypeKey);
							if (count != difficulty.CaseCount)
							{
								needsSync = true;
								break;
							}
						}
						if (needsSync) break;
					}
				}
				if (needsSync) result.Add(schedule.Id);
			}
			return result;
		}
	}
}
