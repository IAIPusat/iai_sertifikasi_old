using IAICertification.Models;

namespace IAICertification.Repositories
{

	public class TimeExtensionRepository : BaseRepository<TimeExtension>
	{
		private static TimeExtensionRepository instance;

		public static TimeExtensionRepository GetInstance()
		{
			return instance ?? (instance = new TimeExtensionRepository());
		}
	}
}