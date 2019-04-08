using IAICertification.Models;
using IAICertification.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.CaseSetting
{
    public class EditViewModel
    {
        private CaseSettingRepository caseSettingRepository;

        public EditViewModel()
        {
            caseSettingRepository = CaseSettingRepository.GetInstance();
        }

        public List<Models.CaseSetting> CaseSettings { get; set; }

        public List<Models.Certification> Certifications { get; set; }

        public List<CaseType> CaseTypes { get; set; }

        public List<CaseDifficulty> CaseDifficulties { get; set; }

        public List<CaseSettingDetailDifficulty> GetDetailDifficulty(CaseSettingDetail detail)
        {
            return caseSettingRepository.GetCaseSettingDetailDifficulties(x => x.CaseSettingId == detail.CaseSettingId
                                && x.CaseTypeId == detail.CaseTypeId && x.CaseSettingDetail.CaseSetting.ValidTo == null)
                                .ToList();
        }
    }
}