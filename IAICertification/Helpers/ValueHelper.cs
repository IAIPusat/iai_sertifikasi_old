using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.Helpers
{
    public class ValueHelper
    {
        private static ValueHelper instance;

        public static ValueHelper GetInstance()
        {
            return instance ?? (instance = new ValueHelper());
        }

        public string StringOrDefault(object obj)
        {
            return obj == null ? "" : obj.ToString();
        }

        public int IntOrDefault(object obj)
        {
            return obj == null ? -1 : Int32.Parse(obj.ToString());
        }
    }
}