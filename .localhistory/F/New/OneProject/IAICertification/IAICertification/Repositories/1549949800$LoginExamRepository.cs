using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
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

        override
        public async Task<List<LoginExam>> Get(Expression<Func<LoginExam, bool>> where)
        {
            DateTime now = DateTime.Now;

            List<LoginExam> data = await DbSet().ToListAsync();

            return DbSet().Where(where).Where(x => x.Expire > now).ToList();
        }
    }
}