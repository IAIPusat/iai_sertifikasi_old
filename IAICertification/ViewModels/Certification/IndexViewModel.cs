using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using IAICertification.Models;

namespace IAICertification.ViewModels.Certification
{

	public class IndexViewModel
	{
		public List<IAICertification.Models.Certification> Certifications { get; set; }

		public bool WithTrash { get; set; }

		[Required]
		public Dictionary<int, bool> Ids { get; set; }
	}
}