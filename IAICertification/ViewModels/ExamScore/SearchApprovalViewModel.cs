using System;

namespace IAICertification.ViewModels.ExamScore
{
	public class SearchApprovalViewModel
	{
		public int CertificationId { get; set; }

		public int CourseId { get; set; }

		public int PeriodId { get; set; }

		public int StatusId { get; set; }

		public DateTime? ExamDate { get; set; }

		public TimeSpan? StartTime { get; set; }

		public DateTime? StartExamDate { get; set; }

		public DateTime? EndExamDate { get; set; }

		public int LocationId { get; set; }
	}
}