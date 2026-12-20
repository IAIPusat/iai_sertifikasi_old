using System.Collections.Generic;
using System.Linq;
using IAICertification.Models;
using IAICertification.Repositories;

namespace IAICertification.ViewModels.CaseSetting
{

	public class EditViewModel
	{
		private CaseSettingRepository caseSettingRepository;

		public List<IAICertification.Models.CaseSetting> CaseSettings { get; set; }

		public List<IAICertification.Models.Certification> Certifications { get; set; }

		public List<CaseType> CaseTypes { get; set; }

		public List<CaseDifficulty> CaseDifficulties { get; set; }

		public EditViewModel()
		{
			caseSettingRepository = CaseSettingRepository.GetInstance();
		}

		public List<CaseSettingDetailDifficulty> GetDetailDifficulty(CaseSettingDetail detail)
		{
			return caseSettingRepository.GetCaseSettingDetailDifficulties((CaseSettingDetailDifficulty x) => x.CaseSettingId == detail.CaseSettingId && x.CaseTypeId == detail.CaseTypeId && x.CaseSettingDetail.CaseSetting.ValidTo == null).ToList();
		}
	}
}
