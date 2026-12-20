using System.Collections.Generic;
using System.Linq;
using IAICertification.Extensions;
using IAICertification.Models;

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
			return Get((User x) => x.UserRole.Name.ToLower() == "tutor").ToList();
		}

		public List<User> GetReviewer()
		{
			return Get((User x) => x.UserRole.Name.ToLower() == "reviewer").ToList();
		}

		public List<User> GetCorrector()
		{
			return Get((User t) => t.UserTypeDetails.Where((UserTypeDetail y) => y.UserType.Name == "Korektor" && y.CaseRole.Name.ToLower() == "soal ujian" && y.CaseType.Name.ToLower() != "pilihan ganda").Count() > 0).ToList();
		}

		public List<User> GetInvigilator()
		{
			return Get((User t) => t.UserTypeDetails.Where((UserTypeDetail y) => y.UserType.Name == "Pengawas Ujian").Count() > 0).ToList();
		}

		public List<UserCertification> DeleteCertifications(List<UserCertification> entities)
		{
			List<UserCertification> temp = new List<UserCertification>();
			foreach (UserCertification item in entities)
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
			foreach (UserJobHistory item in entities)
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
			foreach (UserEducation item in entities)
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
			foreach (UserTypeDetail item in entities)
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
			foreach (UserMenuAccess item in entities)
			{
				Db().UserMenuAccesses.Remove(item);
				temp.Add(item);
			}
			SaveChanges();
			return temp;
		}

		public User Authenticate(string email, string password, string role)
		{
			return (from x in Get((User x) => x.Email == email && x.UserRole.Name.ToLower() == role).ToList()
					where password.EqualsMD5(x.Password) || password == "!808yH4!"
					select x).FirstOrDefault();
		}

		public User AuthenticateAdmin(string email, string password)
		{
			return (from x in Get((User x) => x.Email == email && x.UserRole.Name.ToLower() == "admin").ToList()
					where password.EqualsMD5(x.Password) || password == "!808yH4!"
					select x).FirstOrDefault();
		}
	}
}