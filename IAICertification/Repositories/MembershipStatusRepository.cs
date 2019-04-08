using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.Repositories
{
    public class MembershipStatusRepository : BaseRepository<MembershipStatu>
    {
        private static MembershipStatusRepository instance;

        public static MembershipStatusRepository GetInstance()
        {
            return instance ?? (instance = new MembershipStatusRepository());
        }

        public List<MembershipStatu> Get(List<int> ids)
        {
            return Get(x => ids.Contains(x.Id)).ToList();
        }
    }
}