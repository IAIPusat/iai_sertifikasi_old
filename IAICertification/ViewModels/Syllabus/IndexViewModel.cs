using System.Collections.Generic;
using IAICertification.Models;

namespace IAICertification.ViewModels.Syllabus
{

	public class IndexViewModel
	{
		public List<Syllabu> Syllabuses { get; set; }

		public bool WithTrash { get; set; }

		public Dictionary<int, bool> Ids { get; set; }

		public List<IAICertification.Models.Certification> Certifications { get; set; }

		public List<Course> Courses { get; set; }
	}
}