using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Web;

namespace IAICertification.Repositories
{
    public class CaseRepository : BaseRepository<Case>
    {
        private static CaseRepository instance;

        public static CaseRepository GetInstance()
        {
            return instance ?? (instance = new CaseRepository());
        }

        public List<ExamCase> GetExamCase(Expression<Func<ExamCase, bool>> where)
        {
            return db.ExamCases.Where(where).ToList();
        }

        public int AddHistory(CaseHistory entity)
        {
            db.CaseHistories.Add(entity);
            return SaveChanges();
        }

        public int AddReview(CaseReview entity)
        {
            db.CaseReviews.Add(entity);
            return SaveChanges();
        }

        public CaseChoice RemoveChoice(CaseChoice cc)
        {
            return db.CaseChoices.Remove(cc);
        }
    }
}