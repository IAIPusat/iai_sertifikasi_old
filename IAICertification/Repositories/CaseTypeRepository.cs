using IAICertification.Models;

namespace IAICertification.Repositories
{

	public class CaseTypeRepository : BaseRepository<CaseType>
	{
		private static CaseTypeRepository instance;

		public static CaseTypeRepository GetInstance()
		{
			return instance ?? (instance = new CaseTypeRepository());
		}
	}
}