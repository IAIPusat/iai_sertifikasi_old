using System.Collections.Generic;
using System.Linq;
using IAICertification.Models;

namespace IAICertification.Repositories
{

	public class PeriodRepository : BaseRepository<Period>
	{
		private static PeriodRepository instance;

		public static PeriodRepository GetInstance()
		{
			return instance ?? (instance = new PeriodRepository());
		}

		public List<Period> Get(List<int> ids)
		{
			return Get((Period x) => ids.Contains(x.Id)).ToList();
		}
	}
}
