using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using IAICertification.Models;

namespace IAICertification.Repositories
{

	public class LoginExamRepository : BaseRepository<LoginExam>
	{
		private static LoginExamRepository instance;

		public static LoginExamRepository GetInstance()
		{
			return instance ?? (instance = new LoginExamRepository());
		}

		public new List<LoginExam> Get(Expression<Func<LoginExam, bool>> where)
		{
			DateTime now = DateTime.Now;
			return DbSet().Where(where).ToList();
		}

		public LoginExam GetActive(string memberId)
		{
			return DbSet().FirstOrDefault(x => x.MemberId == memberId && x.Expire > DateTime.Now);
		}

		public int DeleteOtherMemberLogins(string memberId, int keepLoginExamId)
		{
			return Db().Database.ExecuteSqlCommand(
				"DELETE FROM dbo.LoginExam WHERE MemberId = @p0 AND Id <> @p1",
				memberId, keepLoginExamId);
		}

		public static string GetSessionToken(string value)
		{
			if (value != null && value.StartsWith("TRANSFER_PENDING|"))
				return value.Substring("TRANSFER_PENDING|".Length);
			return value != null && value.StartsWith("TRANSFER_APPROVED|") ? value.Substring("TRANSFER_APPROVED|".Length) : value;
		}

		public static bool IsTransferPending(LoginExam login)
		{
			return login != null && login.Token != null && login.Token.StartsWith("TRANSFER_PENDING|");
		}

		public static bool IsTransferApproved(LoginExam login)
		{
			return login != null && login.Token != null && login.Token.StartsWith("TRANSFER_APPROVED|");
		}
	}
}
