using System.Collections.Generic;
using IAICertification.Models;

namespace IAICertification.ViewModels.Exercise
{

	public class IndexViewModel
	{
		public List<IAICertification.Models.Certification> Certifications { get; set; }

		public List<CaseType> CaseTypes { get; set; }
	}
}
