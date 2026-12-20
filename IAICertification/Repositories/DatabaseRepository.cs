using System.Web;
using IAICertification.Models;

namespace IAICertification.Repositories
{
	public class DatabaseRepository : IAISertifikasiEntities
	{
		private static DatabaseRepository instance;

		private static readonly object instanceLock = new object();

		public static DatabaseRepository GetInstance()
		{
			if (HttpContext.Current.Items["DatabaseRepository"] == null)
			{
				lock (instanceLock)
				{
					if (HttpContext.Current.Items["DatabaseRepository"] == null)
					{
						HttpContext.Current.Items.Add("DatabaseRepository", new DatabaseRepository());
					}
				}
			}
			return (DatabaseRepository)HttpContext.Current.Items["DatabaseRepository"];
		}

		public static void RefreshInstance()
		{
			HttpContext.Current.Items["NeedRefresh"] = true;
			lock (instanceLock)
			{
				if ((bool)HttpContext.Current.Items["NeedRefresh"])
				{
					HttpContext.Current.Items["DatabaseRepository"] = new DatabaseRepository();
					HttpContext.Current.Items["NeedRefresh"] = false;
				}
			}
		}
	}
}