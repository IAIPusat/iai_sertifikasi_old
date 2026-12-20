using System;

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