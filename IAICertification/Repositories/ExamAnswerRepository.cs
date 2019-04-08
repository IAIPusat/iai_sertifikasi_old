using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.Repositories
{
    public class ExamAnswerRepository : BaseRepository<ExamAnswer>
    {
        private static ExamAnswerRepository instance;

        public static ExamAnswerRepository GetInstance()
        {
            return instance ?? (instance = new ExamAnswerRepository());
        }
    }
}