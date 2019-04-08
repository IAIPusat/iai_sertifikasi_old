using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.Notification;
using IAICertification.WebServices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace IAICertification.Controllers
{
    public class NotificationController : BaseController
    {
        private NotificationRepository notificationRepository;
        private UserRepository userRepository;
        private MemberWebService memberWebService;

        public NotificationController()
        {
            notificationRepository = NotificationRepository.GetInstance();
            userRepository = UserRepository.GetInstance();
            memberWebService = MemberWebService.GetInstance();
        }

        [AuthorizeUser(Type = "Tutor|Reviewer|Member")]
        public ActionResult Index()
        {
            string id = "";
            
            if (Session[Key.LOGIN_TYPE].ToString() == Key.MEMBER)
                id = ((User)Session[Key.USER]).EmailIAI.ToString();
            else
                id = ((User)Session[Key.USER]).Id.ToString();

            IndexViewModel data = new IndexViewModel
            {
                Request = Request,
                Notifications = notificationRepository.Get(x => x.To == id).OrderByDescending(x => x.SendOn).ToList()
            };

            return View(data);
        }

        [HttpPost]
        [AuthorizeUser(Type = "Tutor|Reviewer|Member")]
        public ActionResult Detail(int id)
        {
            Notification n = notificationRepository.Find(id);
            n.ReadOn = DateTime.Now;
            notificationRepository.Update(n);

            if (Int32.TryParse(n.From, out int userId))
            {
                User u = userRepository.Find(userId);
                if (u != null)
                {
                    n.From = u.Username;
                    var notif1 = new
                    {
                        n.From,
                        n.Subject,
                        SendOn = n.SendOn.ToShortDateString(),
                        Content = HttpUtility.HtmlDecode(n.Content)
                    };
                    return ResponseJson("success", JsonSerialize(notif1));
                }
            }

            Member m = memberWebService.GetMember(Request, n.From);
            if (m != null)
            {
                n.From = m.Name;
                var notif2 = new
                {
                    n.From,
                    n.Subject,
                    SendOn = n.SendOn.ToShortDateString(),
                    Content = HttpUtility.HtmlDecode(n.Content)
                };
                return ResponseJson("success", JsonSerialize(notif2));
            }

            var notif3 = new
            {
                n.From,
                n.Subject,
                SendOn = n.SendOn.ToShortDateString(),
                Content = HttpUtility.HtmlDecode(n.Content)
            };
            return ResponseJson("success", JsonSerialize(notif3));
        }
    }
}