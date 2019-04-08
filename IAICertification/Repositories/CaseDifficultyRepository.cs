using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.Repositories
{
    public class CaseDifficultyRepository : BaseRepository<CaseDifficulty>
    {
        private static CaseDifficultyRepository instance;

        public static CaseDifficultyRepository GetInstance()
        {
            return instance ?? (instance = new CaseDifficultyRepository());
        }
    }
}