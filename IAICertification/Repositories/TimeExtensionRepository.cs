using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.Repositories
{
    public class TimeExtensionRepository : BaseRepository<TimeExtension>
    {
        private static TimeExtensionRepository instance;

        public static TimeExtensionRepository GetInstance()
        {
            return instance ?? (instance = new TimeExtensionRepository());
        }
    }
}