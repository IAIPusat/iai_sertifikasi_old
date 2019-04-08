using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.Repositories
{
    public class CostRepository : BaseRepository<Cost>
    {
        private static CostRepository instance;

        public static CostRepository GetInstance()
        {
            return instance ?? (instance = new CostRepository());
        }
    }
}