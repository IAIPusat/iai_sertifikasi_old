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
        protected static IAISertifikasiEntities db;
        protected IDbSet<T> dbSet;

        protected BaseRepository()
        {
            db = DatabaseRepository.GetInstance();
            dbSet = db.Set<T>();
        }

        protected IAISertifikasiEntities Db()
        {
            return DatabaseRepository.GetInstance();
        }

        public virtual int SaveChanges()
        {
            try
            {
                db.SaveChanges();
                return 0;
            } catch (Exception e)
            {
                return -1;
            }
        }

        public virtual List<T> Get()
        {
            return dbSet.ToList();
        }

        public virtual List<T> Get(Expression<Func<T, bool>> where)
        {
            return dbSet.Where(where).ToList();
        }

        public virtual T Find(int id)
        {
            return dbSet.Find(id);
        }

        public virtual T FirstOrDefault()
        {
            return dbSet.FirstOrDefault();
        }

        public virtual T FirstOrDefault(Expression<Func<T, bool>> where)
        {
            return dbSet.FirstOrDefault(where);
        }

        public virtual T LastOrDefault()
        {
            return dbSet.LastOrDefault();
        }

        public virtual T LastOrDefault(Expression<Func<T, bool>> where)
        {
            return dbSet.LastOrDefault(where);
        }

        public virtual int Add(T entity)
        {
            dbSet.Add(entity);
            return SaveChanges();
        }

        public virtual int Add(List<T> entities)
        {
            foreach (var item in entities)
            {
                dbSet.Add(item);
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
            dbSet.Remove(entity);
            return SaveChanges();
        }

        public virtual int Delete(List<T> entities)
        {
            foreach (var item in entities)
            {
                dbSet.Remove(item);
            }
            return SaveChanges();
        }
    }
}