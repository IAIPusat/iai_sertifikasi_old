using IAICertification.Models;

namespace IAICertification.Repositories
{

	public class CostRepository : BaseRepository<Cost>
	{
		private static CostRepository instance;

		public static CostRepository GetInstance()
		{
			return instance ?? (instance = new CostRepository());
		}
	}
}