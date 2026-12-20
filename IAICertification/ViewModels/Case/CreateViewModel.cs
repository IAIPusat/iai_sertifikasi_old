using System.Collections.Generic;
using IAICertification.Models;

namespace IAICertification.ViewModels.Case
{

	public class CreateViewModel
	{
		public List<IAICertification.Models.Certification> Certifications { get; set; }

		public List<Course> Courses { get; set; }

		public List<CaseType> CaseTypes { get; set; }

		public List<CaseRole> CaseRoles { get; set; }

		public List<Syllabu> Syllabuses { get; set; }

		public List<CaseDifficulty> CaseDifficulties { get; set; }

		public List<IAICertification.Models.Case> Cases { get; set; }

		public bool HasTask { get; set; }
	}
}