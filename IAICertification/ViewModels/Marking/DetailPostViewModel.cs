using System;
using System.Collections.Generic;

namespace IAICertification.ViewModels.Marking
{

	public class DetailPostViewModel
	{
		public Dictionary<string, bool> Ids { get; set; }

		public int CorrectorId { get; set; }

		public int ExamScheduleRegistrationDetailId { get; set; }

		public DateTime Deadline { get; set; }
	}
}