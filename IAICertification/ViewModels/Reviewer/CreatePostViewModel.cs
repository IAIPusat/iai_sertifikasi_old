using System.Collections.Generic;
using IAICertification.Models;

namespace IAICertification.ViewModels.Reviewer
{

	public class CreatePostViewModel
	{
		public List<int> Certifications { get; set; }

		public List<int> CaseRoles { get; set; }

		public List<int> CaseTypes { get; set; }

		public IAICertification.Models.User User { get; set; }
	}
}