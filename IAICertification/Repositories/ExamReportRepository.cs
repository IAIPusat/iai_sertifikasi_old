using IAICertification.Models;

namespace IAICertification.Repositories
{

	public class ExamReportRepository : BaseRepository<ExamReport>
	{
		private static ExamReportRepository instance;

		public static ExamReportRepository GetInstance()
		{
			return instance ?? (instance = new ExamReportRepository());
		}
	}
}