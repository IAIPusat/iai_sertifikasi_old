using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Web;

namespace IAICertification.Repositories
{
    public class SyllabusRepository : BaseRepository<Syllabu>
    {
        private static SyllabusRepository instance;

        public static SyllabusRepository GetInstance()
        {
            return instance ?? (instance = new SyllabusRepository());
        }

        public List<Syllabu> GetActive()
        {
            return Get()
                   .Where(x => x.ValidTo == null
                        || x.ValidTo.Value.Date >= DateTime.Now.Date)
                        .ToList();
        }

        public List<Syllabu> GetActive(Expression<Func<Syllabu, bool>> where)
        {
            return Get(where)
                   .Where(x => x.ValidTo == null
                        || x.ValidTo.Value.Date >= DateTime.Now.Date)
                        .ToList();
        }

        public List<Syllabu> Get(List<int> ids)
        {
            return Get(x => ids.Contains(x.Id)).ToList();
        }

        public List<SyllabusSubMaterial> GetSubMaterials(Expression<Func<SyllabusSubMaterial, bool>> where)
        {
            return Db().SyllabusSubMaterials.Where(where).ToList();
        }

        public SyllabusSubMaterial DeleteSubMaterial(SyllabusSubMaterial entity)
        {
            SyllabusSubMaterial temp = Db().SyllabusSubMaterials.Remove(entity);
            Db().SaveChanges();

            return temp;
        }

        public int UpdateSubMaterial(SyllabusSubMaterial entity)
        {
            return SaveChanges();
        }
    }
}