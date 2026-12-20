// IAICertification, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null
// IAICertification.Repositories.CertificationRepository
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using IAICertification.Models;
using IAICertification.Repositories;

public class CertificationRepository : BaseRepository<Certification>
{
	private static CertificationRepository instance;

	public static CertificationRepository GetInstance()
	{
		return instance ?? (instance = new CertificationRepository());
	}

	public List<Certification> GetActive()
	{
		DateTime now = DateTime.Now.Date;
		return Get((Certification x) => x.ValidTo == null || x.ValidTo >= now).ToList();
	}

	public List<Certification> Get(List<int> ids)
	{
		return Get((Certification x) => ids.Contains(x.Id)).ToList();
	}

	public List<CertificationMember> GetMembers(Expression<Func<CertificationMember, bool>> where)
	{
		return Db().CertificationMembers.Where(where).ToList();
	}

	public int AddMember(CertificationMember entity)
	{
		Db().CertificationMembers.Add(entity);
		return SaveChanges();
	}

	public int UpdateMember(CertificationMember entity)
	{
		return SaveChanges();
	}

	public CertificationMembershipType RemoveMembershipType(CertificationMembershipType entity)
	{
		return Db().CertificationMembershipTypes.Remove(entity);
	}

	public List<CertificationMembershipType> RemoveMembershipTypes(IEnumerable<CertificationMembershipType> entities)
	{
		return Db().CertificationMembershipTypes.RemoveRange(entities).ToList();
	}

	public List<Course> RemoveCourses(IEnumerable<Course> entities)
	{
		return Db().Courses.RemoveRange(entities).ToList();
	}

	public List<CourseHistory> RemoveCourseHistories(IEnumerable<CourseHistory> entities)
	{
		return Db().CourseHistories.RemoveRange(entities).ToList();
	}
}
