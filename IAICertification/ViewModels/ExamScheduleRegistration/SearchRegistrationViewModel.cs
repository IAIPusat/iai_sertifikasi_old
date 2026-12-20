// IAICertification, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null
// IAICertification.ViewModels.ExamScheduleRegistration.SearchRegistrationViewModel
using System;

public class SearchRegistrationViewModel
{
	public int CertificationId { get; set; }

	public int PeriodId { get; set; }

	public int CourseId { get; set; }

	public int StatusId { get; set; }

	public DateTime? ExamDate { get; set; }

	public TimeSpan? StartTime { get; set; }

	public string Keyword { get; set; }
}
