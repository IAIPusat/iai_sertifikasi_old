using System.Collections.Generic;
using IAICertification.Models;

namespace IAICertification.ViewModels.Exam
{

	public class ExamPostViewModel
	{
		public ExamScheduleRegistrationDetail registrationDetail { get; set; }

		public Dictionary<int, string> answers { get; set; }
	}
}