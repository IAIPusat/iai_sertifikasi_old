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
            return Get(x => ids.Contains(x.Id)).ToList();
        }
        
        override
        public List<MembershipType> Get()
        {
            return DbSet().Where(x => x.ParentId == null).ToList();
        }

        public List<MembershipType> GetWithSub()
        {
            return DbSet().ToList();
        }
    }
}