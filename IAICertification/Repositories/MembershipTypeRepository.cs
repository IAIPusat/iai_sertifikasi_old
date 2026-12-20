using System.Collections.Generic;
using System.Linq;
using IAICertification.Models;

namespace IAICertification.Repositories
{

	public class MembershipTypeRepository : BaseRepository<MembershipType>
	{
		private static MembershipTypeRepository instance;

		public static MembershipTypeRepository GetInstance()
		{
			return instance ?? (instance = new MembershipTypeRepository());
		}

		public List<MembershipType> Get(List<int> ids)
		{
			return Get((MembershipType x) => ids.Contains(x.Id));
		}

		public new List<MembershipType> Get()
		{
			return (from x in DbSet()
					where x.ParentId == null
					select x).ToList();
		}
	}
}