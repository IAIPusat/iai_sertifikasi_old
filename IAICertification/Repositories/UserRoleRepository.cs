using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Web;

namespace IAICertification.Repositories
{
    public class UserRoleRepository : BaseRepository<UserRole>
    {
        private static UserRoleRepository instance;

        public static UserRoleRepository GetInstance()
        {
            return instance ?? (instance = new UserRoleRepository());
        }

        public List<UserType> GetTypes(Expression<Func<UserType, bool>> where)
        {
            return Db().UserTypes.Where(where).ToList();
        }
    }
}