using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Mail;
using System.Web;

namespace IAICertification.Helpers
{
    public class MailHelper
    {
        private static MailHelper instance;

        public static MailHelper GetInstance()
        {
            return instance ?? (instance = new MailHelper());
        }

        public bool Send(string subject, string address, string body)
        {
            MailMessage msg = new MailMessage
            {
                Subject = subject,
                Body = body
            };
            msg.To.Add(address);

            return true;
        }
    }
}