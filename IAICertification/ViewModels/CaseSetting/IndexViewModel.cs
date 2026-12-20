using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using IAICertification.Models;

namespace IAICertification.ViewModels.CaseSetting
{
	public class IndexViewModel
	{
		public List<IAICertification.Models.CaseSetting> CaseSettings { get; set; }

		[Required]
		public Dictionary<int, bool> Ids { get; set; }
	}
}