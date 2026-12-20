using System.Collections.Generic;
using IAICertification.Models;

namespace IAICertification.ViewModels.Cost
{

	public class EditViewModel
	{
		public List<PacketCost> PacketCosts { get; set; }

		public List<IAICertification.Models.Cost> Costs { get; set; }

		public List<IAICertification.Models.Certification> Certifications { get; set; }

		public List<Course> Courses { get; set; }

		public List<MembershipStatu> MembershipStatus { get; set; }

		public List<IAICertification.Models.MembershipType> MembershipType { get; set; }
	}
}