using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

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