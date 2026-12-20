// IAICertification, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null
// IAICertification.Extensions.EmailExtension
using System.Net;
using System.Net.Mail;
using IAICertification.Models;

public static class EmailExtension
{
	public static void Send(this Email self, string to)
	{
		Send(self, to, null);
	}

	public static void Send(this Email self, string to, Attachment attachment)
	{
		if (to != null && !(to == ""))
		{
			SmtpClient smtpClient = new SmtpClient("localhost", 25);
			smtpClient.Credentials = new NetworkCredential("iaiglobal", "admin");
			MailMessage mailMessage = new MailMessage
			{
				From = new MailAddress("iaiadmin@iaiglobal.or.id"),
				Subject = self.Name,
				Body = self.Content,
				IsBodyHtml = true
			};
			mailMessage.To.Add(new MailAddress(to));
			if (attachment != null)
			{
				mailMessage.Attachments.Add(attachment);
			}
			smtpClient.Send(mailMessage);
		}
	}

	public static Email Clone(this Email self)
	{
		return new Email
		{
			Name = self.Name,
			Content = self.Content
		};
	}
}
