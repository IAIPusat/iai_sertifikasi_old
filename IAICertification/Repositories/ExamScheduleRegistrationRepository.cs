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
            return Db().ExamScheduleRegistrationDetails.Where(where).ToList();
        }

        public ExamScheduleRegistrationDetail RemoveRegistrationDetail(ExamScheduleRegistrationDetail detail)
        {
            return Db().ExamScheduleRegistrationDetails.Remove(detail);
        }

        public List<ExamScheduleVerification> GetVerifications(Expression<Func<ExamScheduleVerification, bool>> where)
        {
            return Db().ExamScheduleVerifications.Where(where).ToList();
        }

        public ExamScheduleVerification RemoveVerification(ExamScheduleVerification verification)
        {
            return Db().ExamScheduleVerifications.Remove(verification);
        }

        public int AddVerification(ExamScheduleVerification entity)
        {
            Db().ExamScheduleVerifications.Add(entity);
            return SaveChanges();
        }
    }
}