using IAICertification.Constants;
using IAICertification.Helpers;
using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using System.Web;

namespace IAICertification.Repositories
{
    public class BaseRepository<T> where T : class
    {
        protected IAISertifikasiEntities Db()
        {
            return DatabaseRepository.GetInstance();
        }

        public IDbSet<T> DbSet()
        {
            return Db().Set<T>();
        }

        public virtual async Task<int> SaveChanges()
        {
            try
            {
                await Db().SaveChangesAsync();
                
                return 0;
            }
            catch (Exception e)
            {
                //SaveLog(e);
                DatabaseRepository.RefreshInstance();

                return -1;
            }
        }

        public virtual async Task<List<T>> Get()
        {
            return DbSet().ToListAsync();
        }

        public virtual async Task<List<T>> Get(Expression<Func<T, bool>> where)
        {
            List<T> data = await DbSet().Where(where).ToListAsync();

            return data;
        }

        public virtual T Find(int id)
        {
            return DbSet().Find(id);
        }

        public virtual async Task<T> FirstOrDefault()
        {
            T data = await DbSet().FirstOrDefaultAsync();

            return data;
        }

        public virtual async Task<T> FirstOrDefault(Expression<Func<T, bool>> where)
        {
            T data = await DbSet().FirstOrDefaultAsync(where);

            return data;
        }

        public virtual T LastOrDefault()
        {
            return DbSet().LastOrDefault();
        }

        public virtual T LastOrDefault(Expression<Func<T, bool>> where)
        {
            return DbSet().LastOrDefault(where);
        }

        public virtual async Task<int> Add(T entity)
        {
            DbSet().Add(entity);
            return await SaveChanges();
        }

        public virtual async Task<int> Add(List<T> entities)
        {
            foreach (var item in entities)
            {
                DbSet().Add(item);
            }
            return await SaveChanges();
        }

        public virtual async Task<int> Update(T entity)
        {
            return await SaveChanges();
        }

        public virtual async Task<int> Update(List<T> entities)
        {
            return await SaveChanges();
        }

        public virtual async Task<int> Delete(T entity)
        {
            DbSet().Remove(entity);
            return await SaveChanges();
        }

        public virtual async Task<int> Delete(List<T> entities)
        {
            foreach (var item in entities)
            {
                DbSet().Remove(item);
            }
            return await SaveChanges();
        }

        public void SaveLog(Exception e)
        {
            Member member = null;
            User user = null;
            User admin = (User)HttpContext.Current.Session[Key.ADMIN];
            if (HttpContext.Current.Session[Key.LOGIN_TYPE].ToString() == Key.MEMBER)
                member = (Member)HttpContext.Current.Session[Key.USER];
            else
                user = (User)HttpContext.Current.Session[Key.USER];

            String id = (admin == null ? "" : admin.Id.ToString()) + "|" + (user == null ? "" : user.Id.ToString()) + "|" + (member == null ? "" : member.Id);
            int appId = admin == null ? 3 : 4;

            ActivityLog log = new ActivityLog
            {
                ApplicationId = appId,
                UserId = id,
                Description = JSONHelper.GetInstance().Serialize(new
                {
                    Category = "Login",
                    e.Message,
                    Timestamp = DateTime.Now.ToString()
                })
            };
            ActivityLogRepository.GetInstance().Add(log);
        }
    }
}