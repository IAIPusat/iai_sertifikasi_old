using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Web;

namespace IAICertification.Extensions
{
    public static class StringExtension
    {
        public static string ToMoney(this decimal self)
        {
            return string.Format("{0:#,0.#}", self);
        }

        public static string ToTime(this TimeSpan self)
        {
            return self.ToString(@"hh\:mm");
        }

        public static string ToMD5(this string pass)
        {
            MD5 hash = MD5.Create();

            byte[] data = hash.ComputeHash(Encoding.UTF8.GetBytes(pass));
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < data.Length; i++)
            {
                sb.Append(data[i].ToString("x2"));
            }

            return sb.ToString();
        }

        public static bool EqualsMD5(this string src, string dest)
        {
            MD5 hash = MD5.Create();

            string srchash = src.ToMD5();
            StringComparer stringComparer = StringComparer.OrdinalIgnoreCase;

            return stringComparer.Compare(srchash, dest) == 0;
        }

        public static string ToSHA1(this string pass)
        {
            SHA1Managed hash = new SHA1Managed();

            byte[] data = hash.ComputeHash(Encoding.UTF8.GetBytes(pass));
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < data.Length; i++)
            {
                sb.Append(data[i].ToString("x2"));
            }

            return sb.ToString();
        }

        public static bool EqualsSHA1(this string src, string dest)
        {
            SHA1Managed hash = new SHA1Managed();

            string srchash = src.ToSHA1();

            return srchash == dest;
        }
    }
}