using System;
using System.Linq;
using IAICertification.Models;
using IAICertification.Repositories;

namespace IAICertification.Extensions
{
	public static class ExamScheduleExtension
	{
		public static TimeSpan GetRealEndTime(this ExamSchedule self, string memberId)
		{
			int id = self.Id;
			ExamScheduleRegistrationRepository examScheduleRegistrationRepository = ExamScheduleRegistrationRepository.GetInstance();
			ExamScheduleRegistrationDetail detail = examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleRegistration.MemberId == memberId && x.ExamScheduleLocation.ExamScheduleId == id).FirstOrDefault();
			TimeExtension t = detail.TimeExtensions.LastOrDefault() ?? new TimeExtension
			{
				ExtendTime = 0
			};
			return self.EndTime.Add(new TimeSpan(0, t.ExtendTime, 0)).Add(t.LeftTime ?? new TimeSpan(0, 0, 0));
		}
	}
}