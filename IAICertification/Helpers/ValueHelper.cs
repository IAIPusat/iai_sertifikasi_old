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
			if (obj != null)
			{
				return obj.ToString();
			}
			return "";
		}

		public int IntOrDefault(object obj)
		{
			if (obj != null)
			{
				return int.Parse(obj.ToString());
			}
			return -1;
		}
	}
}
