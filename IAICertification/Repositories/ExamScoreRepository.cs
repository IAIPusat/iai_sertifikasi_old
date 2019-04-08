using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Web;

namespace IAICertification.Repositories
{
    public class ExamScoreRepository : BaseRepository<ExamScore>
    {
        private static ExamScoreRepository instance;

        public static ExamScoreRepository GetInstance()
        {
            return instance ?? (instance = new ExamScoreRepository());
        }

        public List<ExamResultVerification> GetVerifications(Expression<Func<ExamResultVerification, bool>> where)
        {
            return Db().ExamResultVerifications.Where(where).ToList();
        }
        
        public List<ExamResultVerificationDetail> GetVerificationDetails(Expression<Func<ExamResultVerificationDetail, bool>> where)
        {
            return Db().ExamResultVerificationDetails.Where(where).ToList();
        }

        public int AddVerification(ExamResultVerification entity)
        {
            Db().ExamResultVerifications.Add(entity);
            return SaveChanges();
        }
    }
}