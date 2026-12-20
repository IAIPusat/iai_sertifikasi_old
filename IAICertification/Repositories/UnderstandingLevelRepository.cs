using IAICertification.Models;

namespace IAICertification.Repositories
{

	public class UnderstandingLevelRepository : BaseRepository<UnderstandingLevel>
	{
		private static UnderstandingLevelRepository instance;

		public static UnderstandingLevelRepository GetInstance()
		{
			return instance ?? (instance = new UnderstandingLevelRepository());
		}
	}
}