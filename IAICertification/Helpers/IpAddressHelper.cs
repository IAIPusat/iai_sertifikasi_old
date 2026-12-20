using System;
using System.Web;

namespace IAICertification.Helpers
{

	public class IpAddressHelper
	{
		public static string GetIP()
		{
			string ip = HttpContext.Current.Request.ServerVariables["HTTP_X_FORWARDED_FOR"];
			if (string.IsNullOrEmpty(ip))
			{
				ip = HttpContext.Current.Request.ServerVariables["REMOTE_ADDR"];
			}
			return ip;
		}

		public static bool InRange(string ip, string lower, string upper)
		{
			try
			{
				string[] ips = ip.Split('.');
				string[] lowers = lower.Split('.');
				string[] uppers = upper.Split('.');
				bool valid = false;
				for (int i = 0; i < ips.Length; i++)
				{
					int a = int.Parse(ips[i]);
					int b = int.Parse(lowers[i]);
					int c = int.Parse(uppers[i]);
					valid = valid || a < b || a > c;
				}
				return !valid;
			}
			catch (Exception)
			{
				return false;
			}
		}
	}
}