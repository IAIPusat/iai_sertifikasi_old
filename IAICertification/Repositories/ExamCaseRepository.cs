using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.Repositories
{
    public class ExamCaseRepository : BaseRepository<ExamCase>
    {
        private static ExamCaseRepository instance;

        public static ExamCaseRepository GetInstance()
        {
            return instance ?? (instance = new ExamCaseRepository());
        }
    }
}