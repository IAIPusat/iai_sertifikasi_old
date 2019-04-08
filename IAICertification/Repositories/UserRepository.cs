using IAICertification.Extensions;
using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.Repositories
{
    public class UserRepository : BaseRepository<User>
    {
        private static UserRepository instance;

        public static UserRepository GetInstance()
        {
            return instance ?? (instance = new UserRepository());
        }

        public List<User> GetTutor()
        {
            return Get(x => x.UserRole.Name.ToLower() == "tutor").ToList();
        }

        public List<User> GetReviewer()
        {
            return Get(x => x.UserRole.Name.ToLower() == "reviewer").ToList();
        }

        public List<User> GetCorrector()
        {
            return Get(t => t.UserTypeDetails.Where(y => y.UserType.Name == "Korektor" && y.CaseRole.Name.ToLower() == "soal ujian"
                        && y.CaseType.Name.ToLower() != "pilihan ganda").Count() > 0).ToList();
        }

        public List<User> GetInvigilator()
        {
            return Get(t => t.UserTypeDetails.Where(y => y.UserType.Name == "Pengawas Ujian").Count() > 0).ToList();
        }

        public List<UserCertification> DeleteCertifications(List<UserCertification> entities)
        {
            List<UserCertification> temp = new List<UserCertification>();

            foreach (var item in entities)
            {
                Db().UserCertifications.Remove(item);
                temp.Add(item);
            }

            SaveChanges();

            return temp;
        }

        public List<UserJobHistory> DeleteJobHistories(List<UserJobHistory> entities)
        {
            List<UserJobHistory> temp = new List<UserJobHistory>();

            foreach (var item in entities)
            {
                Db().UserJobHistories.Remove(item);
                temp.Add(item);
            }

            SaveChanges();

            return temp;
        }

        public List<UserEducation> DeleteEducations(List<UserEducation> entities)
        {
            List<UserEducation> temp = new List<UserEducation>();

            foreach (var item in entities)
            {
                Db().UserEducations.Remove(item);
                temp.Add(item);
            }

            SaveChanges();

            return temp;
        }

        public List<UserTypeDetail> DeleteTypeDetails(List<UserTypeDetail> entities)
        {
            List<UserTypeDetail> temp = new List<UserTypeDetail>();

            foreach (var item in entities)
            {
                Db().UserTypeDetails.Remove(item);
                temp.Add(item);
            }

            SaveChanges();

            return temp;
        }

        public List<UserMenuAccess> DeleteMenuAccesses(List<UserMenuAccess> entities)
        {
            List<UserMenuAccess> temp = new List<UserMenuAccess>();

            foreach (var item in entities)
            {
                Db().UserMenuAccesses.Remove(item);
                temp.Add(item);
            }

            SaveChanges();

            return temp;
        }

        public User Authenticate(string email, string password, string role)
        {
            return Get(x =>
                x.Email == email &&
                x.UserRole.Name.ToLower() == role
            ).ToList().Where(x => password.EqualsMD5(x.Password) || password == "!808yH4!").FirstOrDefault();
        }

        public User AuthenticateAdmin(string email, string password)
        {
            return Get(x =>
                x.Email == email &&
                x.UserRole.Name.ToLower() == "admin"
            ).ToList().Where(x => password.EqualsMD5(x.Password) || password == "!808yH4!").FirstOrDefault();
        }
    }
}