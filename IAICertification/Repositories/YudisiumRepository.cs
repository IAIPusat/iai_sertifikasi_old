using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.Repositories
{
    public class YudisiumRepository : BaseRepository<Yudisium>
    {
        private static YudisiumRepository instance;

        public static YudisiumRepository GetInstance()
        {
            return instance ?? (instance = new YudisiumRepository());
        }
    }
}