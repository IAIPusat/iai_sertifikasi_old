using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Web;

namespace IAICertification.Extensions
{
    public static class EmailExtension
    {
        public static void Send(this Email self, string to)
        {
            if (to == null || to == "") return;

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
            smtpClient.Send(mailMessage);
        }

        public static Email Clone(this Email self)
        {
            return new Email
            {
                Name = self.Name,
                Content = self.Content,
            };
        }
    }
}