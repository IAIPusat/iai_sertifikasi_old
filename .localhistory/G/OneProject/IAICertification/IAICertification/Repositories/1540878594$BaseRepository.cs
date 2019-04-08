using IAICertification.Constants;
using IAICertification.Helpers;
using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Linq.Expressions;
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
            } catch (Exception e)
            {
                User admin = (User)HttpContext.Current.Session[Key.ADMIN];
                User user = (User)HttpContext.Current.Session[Key.USER];

                String id = (admin == null ? "" : admin.Id + "|") + (user == null ? "" : user.Id.ToString());

                JSONHelper jsonHelper = JSONHelper.GetInstance();
                ActivityLog log = new ActivityLog
                {
                    ApplicationId = 3,
                    UserId = user.Id == 0 ? user.EmailIAI : user.Id.ToString(),
                    Description = jsonHelper.Serialize(new
                    {
                        Category = "Login",
                        Message = user.Id == 0 ? "Admin dari membership" : "Admin dari sertifikasi" + " login",
                        Timestamp = DateTime.Now.ToString()
                    })
                };
                ActivityLogRepository.GetInstance().Add(log);

                return -1;
            }
        }

        public virtual List<T> Get()
        {
            return DbSet().ToList();
        }

        public virtual List<T> Get(Expression<Func<T, bool>> where)
        {
            return DbSet().Where(where).ToList();
        }

        public virtual T Find(int id)
        {
            return DbSet().Find(id);
        }

        public virtual T FirstOrDefault()
        {
            return DbSet().FirstOrDefault();
        }

        public virtual T FirstOrDefault(Expression<Func<T, bool>> where)
        {
            return DbSet().FirstOrDefault(where);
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

        public virtual int Update(List<T> entities)
        {
            return SaveChanges();
        }

        public virtual int Delete(T entity)
        {
            DbSet().Remove(entity);
            return SaveChanges();
        }

        public virtual int Delete(List<T> entities)
        {
            foreach (var item in entities)
            {
                DbSet().Remove(item);
            }
            return SaveChanges();
        }
    }
}