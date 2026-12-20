using IAICertification.Models;

namespace IAICertification.Repositories
{

	public class ExamCaseRepository : BaseRepository<ExamCase>
	{
		private static ExamCaseRepository instance;

		public static ExamCaseRepository GetInstance()
		{
			return instance ?? (instance = new ExamCaseRepository());
		}
	}
}