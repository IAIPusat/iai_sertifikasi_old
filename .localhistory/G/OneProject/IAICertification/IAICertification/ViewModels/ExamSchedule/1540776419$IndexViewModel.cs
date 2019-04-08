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
            caseSettingRepository = new CaseSettingRepository();
            examScheduleRepository = new ExamScheduleRepository();
        }

        public List<Models.ExamSchedule> ExamSchedules { get; set; }

        [Required]
        public Dictionary<int, bool> Ids { get; set; }

        public bool IsNeedSynchronize(int examScheduleId)
        {
            Models.ExamSchedule examSchedule = examScheduleRepository.Find(examScheduleId);

            Models.CaseSetting caseSetting = caseSettingRepository.Get(x => x.CourseId == examSchedule.CourseId).FirstOrDefault();
            
            if (examSchedule.ExamDate >= DateTime.Now.Date && examSchedule.ExamScheduleLocations.SelectMany(x => x.ExamScheduleRegistrationDetails).Sum(x => x.ExamCases.Count()) <= 0 || caseSetting == null)
            {
                return true;
            }

            foreach (var item in examSchedule.ExamScheduleLocations.SelectMany(x => x.ExamScheduleRegistrationDetails).ToList())
            {
                foreach (var item1 in caseSetting.CaseSettingDetails)
                {
                    foreach (var item2 in item1.CaseSettingDetailDifficulties)
                    {
                        var a = examSchedule.ExamScheduleLocations.SelectMany(x => x.ExamScheduleRegistrationDetails).SelectMany(x => x.ExamCases);

                        if (examSchedule.ExamScheduleLocations.SelectMany(x => x.ExamScheduleRegistrationDetails).SelectMany(x => x.ExamCases).Count() > 0 &&
                            examSchedule.ExamScheduleLocations.SelectMany(x => x.ExamScheduleRegistrationDetails).SelectMany(x => x.ExamCases).Where(x => x.Case.CaseDifficultyId == item2.CaseDifficultyId && x.Case.CaseMakerDetail.CaseMaking.CaseTypeId == item2.CaseTypeId).Count() != item2.CaseCount)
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