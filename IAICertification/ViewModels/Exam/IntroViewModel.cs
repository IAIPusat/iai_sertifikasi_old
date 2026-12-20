using System.Collections.Generic;
using IAICertification.Models;

namespace IAICertification.ViewModels.Exam
{

	public class IntroViewModel
	{
		public ExamScheduleRegistrationDetail registrationDetail { get; set; }

		public IAICertification.Models.MembershipType memberType { get; set; }

		public Dictionary<string, int> cases { get; set; }
	}
}