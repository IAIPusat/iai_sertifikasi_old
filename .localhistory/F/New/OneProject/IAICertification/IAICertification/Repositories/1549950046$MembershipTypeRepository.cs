using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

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
            return await Get(x => ids.Contains(x.Id)).ToList();
        }
        
        public new List<MembershipType> Get()
        {
            return DbSet().Where(x => x.ParentId == null).ToList();
        }
    }
}