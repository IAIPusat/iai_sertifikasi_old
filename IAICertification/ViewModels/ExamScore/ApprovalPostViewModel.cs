using System.Collections.Generic;

namespace IAICertification.ViewModels.ExamScore
{

	public class ApprovalPostViewModel
	{
		public Dictionary<int, bool> Ids { get; set; }

		public int Status { get; set; }
	}
}