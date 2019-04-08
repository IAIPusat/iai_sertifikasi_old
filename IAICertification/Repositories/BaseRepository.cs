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

        public virtual int SaveChanges()
        {
            try
            {
                Db().SaveChanges();
                
                return 0;
            }
            catch (Exception e)
            {
                DatabaseRepository.RefreshInstance();

                SaveLog(e);
                return -1;
            }
        }

        public virtual async Task<int> SaveChangesAsync()
        {
            try
            {
                await Db().SaveChangesAsync();

                return 0;
            }
            catch (Exception e)
            {
                DatabaseRepository.RefreshInstance();

                SaveLog(e);
                return -1;
            }
        }

        public virtual List<T> Get()
        {
            List<T> data = DbSet().ToList();

            return data;
        }

        public virtual async Task<List<T>> GetAsync()
        {
            List<T> data = await DbSet().ToListAsync();

            return data;
        }

        public virtual List<T> Get(Expression<Func<T, bool>> where)
        {
            List<T> data = DbSet().Where(where).ToList();

            return data;
        }


        public virtual async Task<List<T>> GetAsync(Expression<Func<T, bool>> where)
        {
            List<T> data = await DbSet().Where(where).ToListAsync();

            return data;
        }

        public virtual T Find(int id)
        {
            return DbSet().Find(id);
        }

        public virtual T FirstOrDefault()
        {
            T data = DbSet().FirstOrDefault();

            return data;
        }

        public virtual T FirstOrDefault(Expression<Func<T, bool>> where)
        {
            T data = DbSet().FirstOrDefault(where);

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

        public virtual int Add(T entity)
        {
            DbSet().Add(entity);
            return SaveChanges();
        }


        public virtual async Task<int> AddAsync(T entity)
        {
            DbSet().Add(entity);
            return await SaveChangesAsync();
        }

        public virtual int Add(List<T> entities)
        {
            foreach (var item in entities)
            {
                DbSet().Add(item);
            }
            return SaveChanges();
        }

        public virtual int Update(T entity)
        {
            return SaveChanges();
        }
        
        public virtual async Task<int> UpdateAsync(T entity)
        {
            return await SaveChangesAsync();
        }

        public virtual int Update(List<T> entities)
        {
            return SaveChanges();
        }

        public virtual int Delete(T entity)
        {
            DbSet().Remove(entity);
            return SaveChanges();
        }

        public virtual async Task<int> DeleteAsync(T entity)
        {
            DbSet().Remove(entity);
            return await SaveChangesAsync();
        }

        public virtual int Delete(List<T> entities)
        {
            foreach (var item in entities)
            {
                DbSet().Remove(item);
            }
            return SaveChanges();
        }

        public void SaveLog(Exception e)
        {
            //Member member = null;
            //User user = null;
            //User admin = (User)HttpContext.Current.Session[Key.ADMIN];
            //if (HttpContext.Current.Session[Key.LOGIN_TYPE].ToString() == Key.MEMBER)
            //    member = (Member)HttpContext.Current.Session[Key.USER];
            //else
            //    user = (User)HttpContext.Current.Session[Key.USER];

            //String id = (admin == null ? "" : admin.Id.ToString()) + "|" + (user == null ? "" : user.Id.ToString()) + "|" + (member == null ? "" : member.Id);
            //int appId = admin == null ? 3 : 4;

            ActivityLog log = new ActivityLog
            {
                ApplicationId = 3,
                UserId = "0",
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