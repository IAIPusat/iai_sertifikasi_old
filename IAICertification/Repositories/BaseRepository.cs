// IAICertification, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null
// IAICertification.Repositories.BaseRepository<T>
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using IAICertification.Helpers;
using IAICertification.Models;
using IAICertification.Repositories;

public class BaseRepository<T> where T : class
{
	protected IAISertifikasiEntities Db()
	{
		return DatabaseRepository.GetInstance();
	}

	public DbSet<T> DbSet()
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
		return DbSet().ToList();
	}

	public virtual async Task<List<T>> GetAsync()
	{
		return await DbSet().ToListAsync();
	}

	public virtual List<T> Get(Expression<Func<T, bool>> where)
	{
		return DbSet().Where(where).ToList();
	}

	public virtual async Task<List<T>> GetAsync(Expression<Func<T, bool>> where)
	{
		return await DbSet().Where(where).ToListAsync();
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

	public virtual async Task<int> AddAsync(T entity)
	{
		DbSet().Add(entity);
		return await SaveChangesAsync();
	}

	public virtual int Add(List<T> entities)
	{
		DbSet().AddRange(entities);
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
		DbSet().RemoveRange(entities);
		return SaveChanges();
	}

	public void SaveLog(Exception e)
	{
		ActivityLog log = new ActivityLog
		{
			ApplicationId = 3,
			UserId = "0",
			Description = JSONHelper.GetInstance().Serialize(new
			{
				Category = "Login",
				Message = e.Message,
				Timestamp = DateTime.Now.ToString()
			})
		};
		ActivityLogRepository.GetInstance().Add(log);
	}
}
