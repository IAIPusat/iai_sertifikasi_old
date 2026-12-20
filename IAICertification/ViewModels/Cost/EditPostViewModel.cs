using System.Collections.Generic;
using IAICertification.Models;

namespace IAICertification.ViewModels.Cost
{

	public class EditPostViewModel
	{
		public List<PacketCost> PacketCosts { get; set; }

		public List<IAICertification.Models.Cost> Costs { get; set; }

		public int CertificationId { get; set; }
	}
}