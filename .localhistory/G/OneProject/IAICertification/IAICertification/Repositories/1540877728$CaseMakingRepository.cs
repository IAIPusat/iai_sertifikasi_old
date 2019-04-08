using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Web;

namespace IAICertification.Repositories
{
    public class CaseMakingRepository : BaseRepository<CaseMaking>
    {
        private static CaseMakingRepository instance;

        public static CaseMakingRepository GetInstance()
        {
            return instance ?? (instance = new CaseMakingRepository());
        }

        public CaseMakerDetail GetCaseMakerDetail(int id)
        {
            return Db().CaseMakerDetails.Find(id);
        }

        public List<CaseMakerDetail> GetCaseMakerDetail(Expression<Func<CaseMakerDetail, bool>> where)
        {
            return db.CaseMakerDetails.Where(where).ToList();
        }

        public CaseMakerDetail RemoveCaseMakerDetail(CaseMakerDetail entity)
        {
            return db.CaseMakerDetails.Remove(entity);
        }

        public CaseReviewerDetail GetCaseReviewerDetail(int id)
        {
            return db.CaseReviewerDetails.Find(id);
        }

        public CaseReviewerDetail RemoveCaseReviewerDetail(CaseReviewerDetail entity)
        {
            return db.CaseReviewerDetails.Remove(entity);
        }


        public List<CaseReviewerDetail> GetCaseReviewerDetail(Expression<Func<CaseReviewerDetail, bool>> where)
        {
            return db.CaseReviewerDetails.Where(where).ToList();
        }

        public List<CaseMaking> Get(List<int> ids)
        {
            return Get(x => ids.Contains(x.Id)).ToList();
        }
    }
}