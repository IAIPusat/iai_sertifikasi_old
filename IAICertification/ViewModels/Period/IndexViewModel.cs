using System.Collections.Generic;
using IAICertification.Models;

namespace IAICertification.ViewModels.Period
{

	public class IndexViewModel
	{
		public List<IAICertification.Models.Period> Periods { get; set; }

		public List<IAICertification.Models.Certification> Certifications { get; set; }

		public Dictionary<int, bool> Ids { get; set; }
	}
}