using System.Collections.Generic;
using IAICertification.Models;

namespace IAICertification.ViewModels.Syllabus
{
	public class CreateViewModel
	{
		public List<IAICertification.Models.Certification> Certifications { get; set; }

		public List<Course> Courses { get; set; }

		public List<UnderstandingLevel> Levels { get; set; }
	}
}