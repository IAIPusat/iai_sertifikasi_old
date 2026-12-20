using System.Collections.Generic;
using IAICertification.Models;

namespace IAICertification.ViewModels.CaseMaking
{

	public class EditViewModel
	{
		public List<IAICertification.Models.CaseMaking> CaseMakings { get; set; }

		public List<CaseRole> CaseRoles { get; set; }

		public List<CaseType> CaseTypes { get; set; }

		public List<IAICertification.Models.Certification> Certifications { get; set; }

		public List<IAICertification.Models.User> Tutors { get; set; }

		public List<IAICertification.Models.User> Reviewers { get; set; }
	}
}