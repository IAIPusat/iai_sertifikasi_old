using IAICertification.Models;

namespace IAICertification.Repositories
{

	public class ActivityLogRepository : BaseRepository<ActivityLog>
	{
		private static ActivityLogRepository instance;

		public static ActivityLogRepository GetInstance()
		{
			return instance ?? (instance = new ActivityLogRepository());
		}
	}
}