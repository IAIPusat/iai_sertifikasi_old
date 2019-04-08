using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.Helpers
{
    public class IpAddressHelper
    {
        public static String GetIP()
        {
            String ip = HttpContext.Current.Request.ServerVariables["HTTP_X_FORWARDED_FOR"];

            if (string.IsNullOrEmpty(ip))
                ip = HttpContext.Current.Request.ServerVariables["REMOTE_ADDR"];

            return ip;
        }

        public static bool InRange(string ip, string lower, string upper)
        {
            string[] ips = ip.Split('.');
            string[] lowers = lower.Split('.');
            string[] uppers = upper.Split('.');

            bool valid = false;

            for (int i = 0; i < ips.Length; i++)
            {
                int a = Int32.Parse(ips[i]);
                int b = Int32.Parse(lowers[i]);
                int c = Int32.Parse(uppers[i]);

                valid = valid || (a < b || a > c);
            }

            return !valid;
        }
    }
}