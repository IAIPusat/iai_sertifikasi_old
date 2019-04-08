using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Web;

namespace IAICertification.Repositories
{
    public class DocumentRepository : BaseRepository<Document>
    {
        private static DocumentRepository instance;

        public static DocumentRepository GetInstance()
        {
            return instance ?? (instance = new DocumentRepository());
        }

        public List<DocumentVerification> GetVerifications(Expression<Func<DocumentVerification, bool>> where)
        {
            return Db().DocumentVerifications.Where(where).ToList();
        }

        public int AddVerification(DocumentVerification entity)
        {
            Db().DocumentVerifications.Add(entity);
            return SaveChanges();
        }
    }
}