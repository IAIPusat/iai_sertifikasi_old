using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.Repositories
{
    public class ExamCorrectorRepository : BaseRepository<ExamCorrector>
    {
        private static ExamCorrectorRepository instance;

        public static ExamCorrectorRepository GetInstance()
        {
            return instance ?? (instance = new ExamCorrectorRepository());
        }
    }
}