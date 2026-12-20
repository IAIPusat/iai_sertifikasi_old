using System;
using System.IO;
using System.Net.Mail;
using System.Text;

namespace IAICertification.Helpers
{

	public class AttachmentHelper
	{
		public static Attachment CreateCalendarEvent(string subject, DateTime startDateTime, DateTime endDateTime, string filename)
		{
			return CreateCalendarEvent(subject, startDateTime, endDateTime, "", filename);
		}

		public static Attachment CreateCalendarEvent(string subject, DateTime startDateTime, DateTime endDateTime, string location, string filename)
		{
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.AppendLine("BEGIN:VCALENDAR");
			stringBuilder.AppendLine("VERSION:2.0");
			stringBuilder.AppendLine("PRODID:-//IAI Sertifikasi//NONSGML v1.0//EN");
			stringBuilder.AppendLine("BEGIN:VEVENT");
			string startDateTimeString = startDateTime.ToString("yyyyMMdd'T'HHmmss");
			stringBuilder.AppendLine("DTSTART:" + startDateTimeString);
			string endDateTimeString = endDateTime.ToString("yyyyMMdd'T'HHmmss");
			stringBuilder.AppendLine("DTEND:" + endDateTimeString);
			stringBuilder.AppendLine("SUMMARY:" + subject);
			if (location != "")
			{
				stringBuilder.AppendLine("LOCATION:" + location);
			}
			stringBuilder.AppendLine("END:VEVENT");
			stringBuilder.AppendLine("END:VCALENDAR");
			byte[] byteArray = Encoding.ASCII.GetBytes(stringBuilder.ToString());
			MemoryStream stream = new MemoryStream(byteArray);
			return new Attachment(stream, filename + ".ics");
		}
	}
}