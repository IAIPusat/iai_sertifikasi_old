using System;
using IAICertification.Models;

namespace IAICertification.Extensions
{

	public static class ExamScheduleLocationExtension
	{
		public static DateTime GetStartDateTime(this ExamScheduleLocation self)
		{
			DateTime examDate = self.ExamSchedule.ExamDate;
			TimeSpan examTime = self.ExamSchedule.StartTime;
			return new DateTime(examDate.Year, examDate.Month, examDate.Day, examTime.Hours, examTime.Minutes, examTime.Seconds);
		}

		public static DateTime GetEndDateTime(this ExamScheduleLocation self)
		{
			DateTime examDate = self.ExamSchedule.ExamDate;
			TimeSpan examTime = self.ExamSchedule.EndTime;
			return new DateTime(examDate.Year, examDate.Month, examDate.Day, examTime.Hours, examTime.Minutes, examTime.Seconds);
		}
	}
}
