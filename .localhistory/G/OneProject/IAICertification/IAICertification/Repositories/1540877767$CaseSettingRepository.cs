using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Web;

namespace IAICertification.Repositories
{
    public class CaseSettingRepository : BaseRepository<CaseSetting>
    {
        private static CaseSettingRepository instance;

        public static CaseSettingRepository GetInstance()
        {
            return instance ?? (instance = new CaseSettingRepository());
        }

        public List<CaseSettingDetail> GetCaseSettingDetails(Expression<Func<CaseSettingDetail, bool>> where)
        {
            return db.CaseSettingDetails.Where(where).ToList();
        }

        public CaseSettingDetail RemoveCaseSettingDetails(CaseSettingDetail entity)
        {
            return db.CaseSettingDetails.Remove(entity);
        }

        public List<CaseSettingDetailDifficulty> GetCaseSettingDetailDifficulties(Expression<Func<CaseSettingDetailDifficulty, bool>> where)
        {
            return db.CaseSettingDetailDifficulties.Where(where).ToList();
        }

        public CaseSettingDetailDifficulty RemoveCaseSettingDetailDifficulties(CaseSettingDetailDifficulty entity)
        {
            return db.CaseSettingDetailDifficulties.Remove(entity);
        }
    }
}