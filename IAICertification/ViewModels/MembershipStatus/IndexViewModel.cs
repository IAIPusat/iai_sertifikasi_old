using System.Collections.Generic;
using IAICertification.Models;

namespace IAICertification.ViewModels.MembershipStatus
{

	public class IndexViewModel
	{
		public List<MembershipStatu> MembershipStatuses { get; set; }

		public Dictionary<int, bool> Ids { get; set; }
	}
}