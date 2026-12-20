using System.Collections.Generic;
using IAICertification.Models;

namespace IAICertification.ViewModels.CaseSetting
{

	public class CreateViewModel
	{
		public List<IAICertification.Models.CaseSetting> CaseSettings { get; set; }

		public List<IAICertification.Models.Certification> Certifications { get; set; }

		public List<CaseType> CaseTypes { get; set; }

		public List<CaseDifficulty> CaseDifficulties { get; set; }
	}
}