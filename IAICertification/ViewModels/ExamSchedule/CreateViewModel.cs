using System.Collections.Generic;
using IAICertification.Models;

namespace IAICertification.ViewModels.ExamSchedule
{

	public class CreateViewModel
	{
		public List<IAICertification.Models.Certification> Certifications { get; set; }

		public List<IAICertification.Models.Period> Periods { get; set; }

		public List<IAICertification.Models.Cost> Costs { get; set; }

		public List<Course> Courses { get; set; }

		public Dictionary<Location, WebServiceRegion> Locations { get; set; }

		public List<IAICertification.Models.User> Correctors { get; set; }

		public List<IAICertification.Models.User> Invigilators { get; set; }
	}
}