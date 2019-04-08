using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.Repositories
{
    public class ExamReportRepository : BaseRepository<ExamReport>
    {
        private static ExamReportRepository instance;

        public static ExamReportRepository GetInstance()
        {
            return instance ?? (instance = new ExamReportRepository());
        }
    }
}