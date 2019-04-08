using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.Repositories
{
    public class ExamLogRepository : BaseRepository<ExamLog>
    {
        private static ExamLogRepository instance;

        public static ExamLogRepository GetInstance()
        {
            return instance ?? (instance = new ExamLogRepository());
        }
    }
}