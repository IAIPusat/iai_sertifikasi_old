using IAICertification.Models;

namespace IAICertification.Repositories
{

	public class NotificationRepository : BaseRepository<Notification>
	{
		private static NotificationRepository instance;

		public static NotificationRepository GetInstance()
		{
			return instance ?? (instance = new NotificationRepository());
		}
	}
}