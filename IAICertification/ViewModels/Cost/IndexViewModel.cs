using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using IAICertification.Models;

using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.Cost
{
	public class IndexViewModel
	{
		public List<PacketCost> Costs { get; set; }

		public bool WithTrash { get; set; }

		[Required]
		public Dictionary<int, bool> Ids { get; set; }
	}
}