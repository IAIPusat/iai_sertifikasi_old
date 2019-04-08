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

        public List<CaseSetting> GetAll()
        {
            return Db().CaseSettings.ToList();
        }

        public new List<CaseSetting> Get()
        {
            return Db().CaseSettings.Where(x => x.ValidTo == null).ToList();
        }

        public List<CaseSettingDetail> GetCaseSettingDetails(Expression<Func<CaseSettingDetail, bool>> where)
        {
            return Db().CaseSettingDetails.Where(where).ToList();
        }

        public CaseSettingDetail RemoveCaseSettingDetails(CaseSettingDetail entity)
        {
            return Db().CaseSettingDetails.Remove(entity);
        }

        public List<CaseSettingDetailDifficulty> GetCaseSettingDetailDifficulties(Expression<Func<CaseSettingDetailDifficulty, bool>> where)
        {
            return Db().CaseSettingDetailDifficulties.Where(where).ToList();
        }

        public CaseSettingDetailDifficulty RemoveCaseSettingDetailDifficulties(CaseSettingDetailDifficulty entity)
        {
            return Db().CaseSettingDetailDifficulties.Remove(entity);
        }
    }
}