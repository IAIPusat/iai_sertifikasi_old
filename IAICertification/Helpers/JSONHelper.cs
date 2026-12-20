using System.Web.Script.Serialization;

namespace IAICertification.Helpers
{

	public class JSONHelper
	{
		private static JSONHelper instance;

		private JavaScriptSerializer jss;

		public static JSONHelper GetInstance()
		{
			return instance ?? (instance = new JSONHelper());
		}

		private JSONHelper()
		{
			jss = new JavaScriptSerializer();
			jss.MaxJsonLength = int.MaxValue;
		}

		public object Deserialize(string json)
		{
			return jss.DeserializeObject(json);
		}

		public string Serialize(object obj)
		{
			return jss.Serialize(obj);
		}
	}
}