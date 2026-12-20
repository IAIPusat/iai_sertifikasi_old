using IAICertification.Models;

namespace IAICertification.Repositories
{

	public class YudisiumRepository : BaseRepository<Yudisium>
	{
		private static YudisiumRepository instance;

		public static YudisiumRepository GetInstance()
		{
			return instance ?? (instance = new YudisiumRepository());
		}
	}
}