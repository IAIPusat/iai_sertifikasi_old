using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.Repositories
{
    public class LoginExamRepository : BaseRepository<LoginExam>
    {
        private static AccessRepository instance;

        public static AccessRepository GetInstance()
        {
            return instance ?? (instance = new AccessRepository());
        }
    }
}