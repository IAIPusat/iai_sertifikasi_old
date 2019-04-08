using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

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
            return Get(x => ids.Contains(x.Id)).ToList();
        }
    }
}