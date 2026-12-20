using System.Collections.Generic;

namespace IAICertification.ViewModels.Document
{

	public class VerificationPostViewModel
	{
		public Dictionary<int, bool> Ids { get; set; }

		public int Status { get; set; }

		public string Description { get; set; }
	}
}
