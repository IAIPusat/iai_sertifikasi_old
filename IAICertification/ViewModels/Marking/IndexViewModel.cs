using System;
using System.Collections.Generic;
using IAICertification.Models;

namespace IAICertification.ViewModels.Marking
{

	public class IndexViewModel
	{
		public List<CorrectionHistory> Histories { get; set; }

		public List<ExamScoresHistory> Exams { get; set; }

		public List<IAICertification.Models.Certification> Certifications { get; set; }

		public List<IAICertification.Models.Period> Periods { get; set; }

		public List<Course> Courses { get; set; }

		public List<DateTime> ExamDates { get; set; }

		public List<string> StartTimes { get; set; }

		public int CertificationId { get; set; }

		public int CourseId { get; set; }

		public int PeriodId { get; set; }

		public DateTime ExamDate { get; set; }

		public TimeSpan StartTime { get; set; }
	}
}