using System;
using IAICertification.Models;

namespace IAICertification.ViewModels.Marking
{

	public class CorrectionHistory
	{
		public IAICertification.Models.ExamSchedule ExamSchedule { get; set; }

		public int ExamRegistrationDetailId { get; set; }

		public DateTime Deadline { get; set; }

		public int NumberOfExaminee { get; set; }

		public int NumberOfCorrectionDone { get; set; }

		public string Status { get; set; }
	}
}