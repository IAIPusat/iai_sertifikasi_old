using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Web;

namespace IAICertification.Repositories
{
    public class ExamScheduleRegistrationRepository : BaseRepository<ExamScheduleRegistration>
    {
        private static ExamScheduleRegistrationRepository instance;

        public static ExamScheduleRegistrationRepository GetInstance()
        {
            return instance ?? (instance = new ExamScheduleRegistrationRepository());
        }

        public List<ExamScheduleRegistrationDetail> GetRegistrationDetails(Expression<Func<ExamScheduleRegistrationDetail, bool>> where)
        {
            return db.ExamScheduleRegistrationDetails.Where(where).ToList();
        }

        public List<ExamScheduleVerification> GetVerifications(Expression<Func<ExamScheduleVerification, bool>> where)
        {
            return db.ExamScheduleVerifications.Where(where).ToList();
        }

        public int AddVerification(ExamScheduleVerification entity)
        {
            db.ExamScheduleVerifications.Add(entity);
            return SaveChanges();
        }
    }
}