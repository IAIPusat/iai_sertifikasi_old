using IAICertification.Models;

namespace IAICertification.Repositories
{

	public class ExamResultRepository : BaseRepository<ExamResult>
	{
		private static ExamResultRepository instance;

		public static ExamResultRepository GetInstance()
		{
			return instance ?? (instance = new ExamResultRepository());
		}
	}
}