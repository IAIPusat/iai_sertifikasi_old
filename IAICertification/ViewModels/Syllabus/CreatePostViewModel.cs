using System.Collections.Generic;
using IAICertification.Models;

namespace IAICertification.ViewModels.Syllabus
{

	public class CreatePostViewModel
	{
		public Syllabu Syllabus { get; set; }

		public Dictionary<int, string> SubMaterials { get; set; }
	}
}