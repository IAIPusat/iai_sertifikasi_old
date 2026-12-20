using IAICertification.Models;

namespace IAICertification.Repositories
{

	public class AccessRepository : BaseRepository<Access>
	{
		private static AccessRepository instance;

		public static AccessRepository GetInstance()
		{
			return instance ?? (instance = new AccessRepository());
		}
	}
}