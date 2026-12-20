using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using IAICertification.Models;

namespace IAICertification.ViewModels.CaseMaking
{

	public class IndexViewModel
	{
		public List<IAICertification.Models.CaseMaking> CaseMakings { get; set; }

		[Required]
		public Dictionary<int, bool> Ids { get; set; }
	}
}