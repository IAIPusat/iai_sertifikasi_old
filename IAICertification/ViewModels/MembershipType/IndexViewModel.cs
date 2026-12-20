using System.Collections.Generic;
using IAICertification.Models;

namespace IAICertification.ViewModels.MembershipType
{
	public class IndexViewModel
	{
		public List<IAICertification.Models.MembershipType> MembershipTypes { get; set; }

		public Dictionary<int, bool> Ids { get; set; }
	}
}