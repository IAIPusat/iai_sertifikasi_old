using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.Repositories
{
    public class UnderstandingLevelRepository : BaseRepository<UnderstandingLevel>
    {
        private static UnderstandingLevelRepository instance;

        public static UnderstandingLevelRepository GetInstance()
        {
            return instance ?? (instance = new UnderstandingLevelRepository());
        }
    }
}