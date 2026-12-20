using System.Collections.Generic;
using IAICertification.Models;

namespace IAICertification.ViewModels.Region
{

	public class IndexViewModel
	{
		public List<WebServiceRegion> Regions { get; set; }

		public Dictionary<int, bool> Ids { get; set; }
	}
}