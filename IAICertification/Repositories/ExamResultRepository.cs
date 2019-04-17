using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.Repositories
{
    public class ExamResultRepository : BaseRepository<ExamResult>
    {
        private static ExamResultRepository instance;

        public static ExamResultRepository GetInstance()
        {
            return instance ?? (instance = new ExamResultRepository());
        }
    }
}