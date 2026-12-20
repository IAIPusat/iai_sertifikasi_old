using System.Collections.Generic;
using IAICertification.Models;

namespace IAICertification.ViewModels.Cost
{

	public class CreateViewModel
	{
		public IAICertification.Models.Certification Certification { get; set; }

		public PacketCost PacketCost { get; set; }

		public List<IAICertification.Models.Certification> Certifications { get; set; }

		public List<IAICertification.Models.Cost> Costs { get; set; }

		public List<Course> Courses { get; set; }

		public List<MembershipStatu> MembershipStatus { get; set; }

		public List<IAICertification.Models.MembershipType> MembershipType { get; set; }
	}
}