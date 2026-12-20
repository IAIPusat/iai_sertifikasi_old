using IAICertification.Models;

namespace IAICertification.Repositories
{

	public class ExamLogRepository : BaseRepository<ExamLog>
	{
		private static ExamLogRepository instance;

		public static ExamLogRepository GetInstance()
		{
			return instance ?? (instance = new ExamLogRepository());
		}
	}
}