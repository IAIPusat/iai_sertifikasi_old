using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Script.Serialization;

namespace IAICertification.Helpers
{
    public class JSONHelper
    {
        private static JSONHelper instance;

        public static JSONHelper GetInstance()
        {
            return instance ?? (instance = new JSONHelper());
        }

        private JavaScriptSerializer jss;

        private JSONHelper()
        {
            jss = new JavaScriptSerializer();
        }

        public object Deserialize(String json)
        {
            return jss.DeserializeObject(json);
        }

        public string Serialize(object obj)
        {
            return jss.Serialize(obj);
        }
    }
}