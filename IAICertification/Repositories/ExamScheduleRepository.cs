using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Web;

namespace IAICertification.Repositories
{
    public class ExamScheduleRepository : BaseRepository<ExamSchedule>
    {
        private static ExamScheduleRepository instance;

        public static ExamScheduleRepository GetInstance()
        {
            return instance ?? (instance = new ExamScheduleRepository());
        }

        public List<ExamScheduleLocation> GetLocations(Expression<Func<ExamScheduleLocation, bool>> where)
        {
            return Db().ExamScheduleLocations.Where(where).ToList();
        }

        public List<ExamSchedule> Get(List<int> ids)
        {
            return Get(x => ids.Contains(x.Id)).ToList();
        }

        public List<ExamScheduleLocationInvigilator> GetInvigilators(Expression<Func<ExamScheduleLocationInvigilator, bool>> where)
        {
            return Db().ExamScheduleLocationInvigilators
                .Where(where)
                .ToList();
        }

        public ExamScheduleLocation RemoveLocation(ExamScheduleLocation examScheduleLocation)
        {
            return Db().ExamScheduleLocations.Remove(examScheduleLocation);
        }
    }
}