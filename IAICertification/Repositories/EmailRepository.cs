using IAICertification.Models;

namespace IAICertification.Repositories
{
	public class EmailRepository : BaseRepository<Email>
	{
		private static EmailRepository instance;

		public static EmailRepository GetInstance()
		{
			return instance ?? (instance = new EmailRepository());
		}
	}
}