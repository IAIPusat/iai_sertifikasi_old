namespace IAICertification.ViewModels.ExamScheduleRegistration
{
	public class SearchMyExamScheduleViewModel
	{
		public int CertificationId { get; set; }

		public int PeriodId { get; set; }

		public string Date { get; set; }

		public string Time { get; set; }

		public int RegionId { get; set; }

		public int LocationId { get; set; }

		public int StatusId { get; set; }
	}
}