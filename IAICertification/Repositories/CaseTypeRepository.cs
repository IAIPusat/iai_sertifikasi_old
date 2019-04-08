using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.Repositories
{
    public class CaseTypeRepository : BaseRepository<CaseType>
    {
        private static CaseTypeRepository instance;

        public static CaseTypeRepository GetInstance()
        {
            return instance ?? (instance = new CaseTypeRepository());
        }
    }
}