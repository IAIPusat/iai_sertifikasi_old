using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.Extensions
{
    public static class ExamScheduleLocationExtension
    {
        public static DateTime GetStartDateTime(this ExamScheduleLocation self)
        {
            DateTime examDate = self.ExamSchedule.ExamDate;
            TimeSpan examTime = self.ExamSchedule.StartTime;

            DateTime dt = new DateTime(examDate.Year, examDate.Month, examDate.Day, examTime.Hours, examTime.Minutes, examTime.Seconds);
            double add = self.Location.Region.TimeDiff;

            dt = dt.AddHours(add);

            return dt;
        }

        public static DateTime GetEndDateTime(this ExamScheduleLocation self)
        {
            DateTime examDate = self.ExamSchedule.ExamDate;
            TimeSpan examTime = self.ExamSchedule.EndTime;

            DateTime dt = new DateTime(examDate.Year, examDate.Month, examDate.Day, examTime.Hours, examTime.Minutes, examTime.Seconds);
            double add = self.Location.Region.TimeDiff;

            dt = dt.AddHours(add);

            return dt;
        }
    }
}