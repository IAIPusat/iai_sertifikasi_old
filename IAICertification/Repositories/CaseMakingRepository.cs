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
            return Db().CaseMakerDetails.Where(where).ToList();
        }

        public CaseMakerDetail RemoveCaseMakerDetail(CaseMakerDetail entity)
        {
            return Db().CaseMakerDetails.Remove(entity);
        }

        public CaseReviewerDetail GetCaseReviewerDetail(int id)
        {
            return Db().CaseReviewerDetails.Find(id);
        }

        public CaseReviewerDetail RemoveCaseReviewerDetail(CaseReviewerDetail entity)
        {
            return Db().CaseReviewerDetails.Remove(entity);
        }


        public List<CaseReviewerDetail> GetCaseReviewerDetail(Expression<Func<CaseReviewerDetail, bool>> where)
        {
            return Db().CaseReviewerDetails.Where(where).ToList();
        }

        public List<CaseMaking> Get(List<int> ids)
        {
            return Get(x => ids.Contains(x.Id)).ToList();
        }
    }
}