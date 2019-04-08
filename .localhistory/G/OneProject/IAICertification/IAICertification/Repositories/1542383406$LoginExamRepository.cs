using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.Repositories
{
    public class LoginExamRepository : BaseRepository<LoginExam>
    {
        private static LoginExamRepository instance;

        public static LoginExamRepository GetInstance()
        {
            return instance ?? (instance = new LoginExamRepository());
        }

        public virtual List<T> Get(Expression<Func<T, bool>> where)
        {
            return DbSet().Where(where).ToList();
        }
    }
}