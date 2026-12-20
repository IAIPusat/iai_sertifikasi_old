using System.Collections.Generic;
using IAICertification.Models;

namespace IAICertification.ViewModels.User
{

	public class CreateViewModel
	{
		public List<Menu> Menus { get; set; }

		public List<Access> Accesses { get; set; }
	}
}