using System;
using IAICertification.Models;

namespace IAICertification.ViewModels.Marking
{

	public class ExamScoresHistory
	{
		public IAICertification.Models.Member Member { get; set; }

		public int RegistrationDetailId { get; set; }

		public string ExamMemberId { get; set; }

		public int MultipleChoiceScore { get; set; }

		public int EssayScore { get; set; }

		public int CasesScore { get; set; }

		public int MultipleChoiceCount { get; set; }

		public int EssayCount { get; set; }

		public int CasesCount { get; set; }

		public DateTime Deadline { get; set; }

		public bool IsCorrected { get; set; }
	}
}