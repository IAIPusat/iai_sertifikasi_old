using IAICertification.Models;
using IAICertification.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.Extensions
{
    public static class ExamScheduleExtension
    {
        public static TimeSpan GetRealEndTime(this ExamSchedule self, string memberId)
        {
            int id = self.Id;

            ExamScheduleRegistrationRepository examScheduleRegistrationRepository = ExamScheduleRegistrationRepository.GetInstance();
            ExamScheduleRegistrationDetail detail =  examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == memberId
                && x.ExamScheduleLocation.ExamScheduleId == id).FirstOrDefault();

            TimeExtension t = detail.TimeExtensions.LastOrDefault() ?? new TimeExtension
            {
                ExtendTime = 0
            };

            return self.EndTime.Add(new TimeSpan(0, t.ExtendTime, 0)).Add(t.LeftTime ?? new TimeSpan(0, 0, 0));
        }
    }
}