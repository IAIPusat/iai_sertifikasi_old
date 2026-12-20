namespace IAICertification.ViewModels.Case
{

	public class TutorCaseViewModel
	{
		public int Id { get; set; }

		public string Question { get; set; }

		public string Answer { get; set; }

		public int? GroupId { get; set; }

		public string CaseRole { get; set; }

		public string CaseType { get; set; }

		public string CaseDifficulty { get; set; }

		public string Certification { get; set; }

		public string Course { get; set; }
	}
}