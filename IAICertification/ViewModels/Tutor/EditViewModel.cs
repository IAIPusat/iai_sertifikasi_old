using System.Collections.Generic;
using IAICertification.Models;

namespace IAICertification.ViewModels.Tutor
{

	public class EditViewModel
	{
		public List<UserType> UserTypes { get; set; }

		public IAICertification.Models.User User { get; set; }

		public List<Province> Provinces { get; set; }

		public List<City> Cities { get; set; }

		public List<CaseRole> CaseRoles { get; set; }

		public List<CaseType> CaseTypes { get; set; }

		public List<IAICertification.Models.Certification> Certifications { get; set; }
	}
}