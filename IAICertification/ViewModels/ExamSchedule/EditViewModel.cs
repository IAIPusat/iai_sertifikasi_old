using System.Collections.Generic;
using IAICertification.Models;

namespace IAICertification.ViewModels.ExamSchedule
{

	public class EditViewModel : CreateViewModel
	{
		public int Certification { get; set; }

		public int Period { get; set; }

		public int Course { get; set; }

		public List<IAICertification.Models.ExamSchedule> ExamSchedules { get; set; }
	}
}