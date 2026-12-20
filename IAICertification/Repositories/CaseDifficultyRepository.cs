using IAICertification.Models;

namespace IAICertification.Repositories
{

	public class CaseDifficultyRepository : BaseRepository<CaseDifficulty>
	{
		private static CaseDifficultyRepository instance;

		public static CaseDifficultyRepository GetInstance()
		{
			return instance ?? (instance = new CaseDifficultyRepository());
		}
	}
}