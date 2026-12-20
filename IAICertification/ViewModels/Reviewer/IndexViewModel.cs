using System.Collections.Generic;
using IAICertification.Models;

namespace IAICertification.ViewModels.Reviewer
{

	public class IndexViewModel
	{
		public List<IAICertification.Models.User> Users { get; set; }

		public Dictionary<int, bool> Ids { get; set; }
	}
}