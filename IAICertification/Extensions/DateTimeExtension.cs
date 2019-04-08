using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.Extensions
{
    public static class DateTimeExtension
    {
        public static string ToGeneralDate(this DateTime date)
        {
            return date.ToString("dd/MM/yyyy");
        }
    }
}