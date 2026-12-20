using System.Collections.Generic;
using IAICertification.Models;

namespace IAICertification.ViewModels.Syllabus
{

	public class EditPostViewModel
	{
		public Syllabu Syllabus { get; set; }

		public Dictionary<int, string> SubMaterials { get; set; }
	}
}