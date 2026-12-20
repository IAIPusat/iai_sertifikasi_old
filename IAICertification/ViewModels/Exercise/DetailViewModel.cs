using System.Collections.Generic;
using IAICertification.Models;

namespace IAICertification.ViewModels.Exercise
{

	public class DetailViewModel
	{
		public List<IAICertification.Models.Case> Cases { get; set; }

		public Dictionary<int, string> Answers { get; set; }
	}
}