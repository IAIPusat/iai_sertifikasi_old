using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace IAICertification.ViewModels.ExamScheduleRegistration
{

	public class CreatePostViewModel
	{
		[Required]
		public Dictionary<int, bool> Ids { get; set; }

		[Required]
		[Range(1, 1000000)]
		public int MembershipType { get; set; }

		[Required]
		public bool Agreement { get; set; }
	}
}