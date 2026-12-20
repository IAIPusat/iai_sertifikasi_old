using System.Collections.Generic;
using IAICertification.Models;

namespace IAICertification.ViewModels.ExamScore
{

	public class CreateViewModel
	{
		public int USERID;

		public int ExamScheduleRegistrationId { get; set; }

		public string MemberId { get; set; }

		public string MemberName { get; set; }

		public List<ExamCase> EssayCases { get; set; }

		public List<ExamAnswer> EssayAnswers { get; set; }

		public List<ExamCase> CasesCases { get; set; }

		public List<ExamAnswer> CasesAnswers { get; set; }

		public Dictionary<int, SubmitScore> EssayScores { get; set; }

		public Dictionary<int, SubmitScore> CasesScores { get; set; }
	}
}