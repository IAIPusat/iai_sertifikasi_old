namespace IAICertification.Models
{

	public class FinalScoreDetail
	{
		public int FinalScoreId { get; set; }

		public int ExamScheduleRegistrationDetailId { get; set; }

		public int Percentage { get; set; }

		public virtual ExamScheduleRegistrationDetail ExamScheduleRegistrationDetail { get; set; }

		public virtual FinalScore FinalScore { get; set; }
	}
}