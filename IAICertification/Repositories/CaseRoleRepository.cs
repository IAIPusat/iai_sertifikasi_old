using IAICertification.Models;

namespace IAICertification.Repositories
{

	public class CaseRoleRepository : BaseRepository<CaseRole>
	{
		private static CaseRoleRepository instance;

		public static CaseRoleRepository GetInstance()
		{
			return instance ?? (instance = new CaseRoleRepository());
		}
	}
}