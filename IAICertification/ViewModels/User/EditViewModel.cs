using System.Collections.Generic;
using IAICertification.Models;

namespace IAICertification.ViewModels.User
{

	public class EditViewModel
	{
		public List<Menu> Menus { get; set; }

		public List<Access> Accesses { get; set; }

		public List<IAICertification.Models.User> Users { get; set; }
	}
}