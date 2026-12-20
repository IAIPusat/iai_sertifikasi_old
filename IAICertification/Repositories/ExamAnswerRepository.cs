using IAICertification.Models;

namespace IAICertification.Repositories
{

	public class ExamAnswerRepository : BaseRepository<ExamAnswer>
	{
		private static ExamAnswerRepository instance;

		public static ExamAnswerRepository GetInstance()
		{
			return instance ?? (instance = new ExamAnswerRepository());
		}
	}
}