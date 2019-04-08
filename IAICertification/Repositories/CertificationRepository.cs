using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Web;

namespace IAICertification.Repositories
{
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

            return Get(x => x.ValidTo == null || x.ValidTo >= now).ToList();
        }

        public List<Certification> Get(List<int> ids)
        {
            return Get(x => ids.Contains(x.Id)).ToList();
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

        public CertificationMembershipType RemoveMembershipType(CertificationMembershipType entity)
        {
            return Db().CertificationMembershipTypes.Remove(entity);
        }

        public List<CertificationMembershipType> RemoveMembershipTypes(IEnumerable<CertificationMembershipType> entities)
        {
            return Db().CertificationMembershipTypes.RemoveRange(entities).ToList();
        }
    }
}