using IAICertification.Models;

namespace IAICertification.Repositories
{

	public class ExamCorrectorRepository : BaseRepository<ExamCorrector>
	{
		private static ExamCorrectorRepository instance;

		public static ExamCorrectorRepository GetInstance()
		{
			return instance ?? (instance = new ExamCorrectorRepository());
		}
	}
}