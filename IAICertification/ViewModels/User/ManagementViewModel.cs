using System.Collections.Generic;
using IAICertification.Models;

namespace IAICertification.ViewModels.User
{

	public class ManagementViewModel
	{
		public List<IAICertification.Models.User> Users { get; set; }

		public Dictionary<int, bool> Ids { get; set; }
	}
}