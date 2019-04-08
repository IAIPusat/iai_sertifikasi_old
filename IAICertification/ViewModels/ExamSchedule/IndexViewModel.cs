using IAICertification.Repositories;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.ExamSchedule
{
    public class IndexViewModel
    {
        private CaseSettingRepository caseSettingRepository;
        private ExamScheduleRepository examScheduleRepository;

        public IndexViewModel()
        {
            caseSettingRepository = CaseSettingRepository.GetInstance();
            examScheduleRepository = ExamScheduleRepository.GetInstance();
        }

        public List<Models.ExamSchedule> ExamSchedules { get; set; }

        [Required]
        public Dictionary<int, bool> Ids { get; set; }

        public bool IsNeedSynchronize(int examScheduleId)
        {
            Models.ExamSchedule examSchedule = examScheduleRepository.Find(examScheduleId);

            Models.ExamCase tempExamCase = examSchedule.ExamScheduleLocations
                .SelectMany(x => x.ExamScheduleRegistrationDetails)
                .SelectMany(x => x.ExamCases)
                .OrderBy(x => x.GeneratedAt)
                .LastOrDefault();

            Models.CaseSetting caseSetting = caseSettingRepository.Get(x => x.CourseId == examSchedule.CourseId).Where(x =>
                    (x.ValidTo != null && tempExamCase != null && x.ValidTo > tempExamCase.GeneratedAt) || x.ValidTo == null)
                    .OrderBy(x => x.Id)
                    .FirstOrDefault();
            
            if ((examSchedule.ExamDate.Add(examSchedule.StartTime) > DateTime.Now && examSchedule.ExamScheduleLocations.SelectMany(x => x.ExamScheduleRegistrationDetails.Where(y => y.ExamScheduleVerifications.Count() > 0 && y.ExamScheduleVerifications.LastOrDefault().Approved == 1)).Sum(x => x.ExamCases.Count()) <= 0 
                && examSchedule.ExamScheduleLocations.Sum(x => x.ExamScheduleRegistrationDetails.Where(y => y.ExamScheduleVerifications.Count() > 0 && y.ExamScheduleVerifications.LastOrDefault().Approved == 1).Count()) > 0) || caseSetting == null)
            {
                return true;
            }

            foreach (var item in examSchedule.ExamScheduleLocations.SelectMany(x => x.ExamScheduleRegistrationDetails.Where(y => y.ExamScheduleVerifications.Count() > 0 && y.ExamScheduleVerifications.LastOrDefault().Approved == 1)).ToList())
            {
                if (item.ExamCases.Count() <= 0)
                {
                    return true;
                }

                foreach (var item1 in caseSetting.CaseSettingDetails)
                {
                    foreach (var item2 in item1.CaseSettingDetailDifficulties)
                    {
                        var temp = item.ExamCases.Where(x => x.Case.CaseDifficultyId == item2.CaseDifficultyId && x.Case.CaseMakerDetail.CaseMaking.CaseTypeId == item1.CaseTypeId).ToList();

                        if (item.ExamCases.Count() > 0 &&
                            item.ExamCases.Where(x => x.Case.CaseDifficultyId == item2.CaseDifficultyId && x.Case.CaseMakerDetail.CaseMaking.CaseTypeId == item1.CaseTypeId).Count() != item2.CaseCount)
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }
    }
}