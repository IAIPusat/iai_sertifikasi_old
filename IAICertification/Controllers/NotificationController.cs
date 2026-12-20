using System;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.Notification;
using IAICertification.WebServices;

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

		[AuthorizeUser(Type = "Tutor")]
		public ActionResult IndexTutor()
		{
			return IndexTutorReviewerMember();
		}

		[AuthorizeUser(Type = "Reviewer")]
		public ActionResult IndexReviewer()
		{
			return IndexTutorReviewerMember();
		}

		[AuthorizeUser(Type = "Member")]
		public ActionResult IndexMember()
		{
			return IndexTutorReviewerMember();
		}

		[AuthorizeUser(Type = "Tutor|Reviewer|Member")]
		public ActionResult IndexTutorReviewerMember()
		{
			string id = "";
			if (base.Session[Key.LOGIN_TYPE].ToString() == Key.MEMBER)
			{
				id = ((User)base.Session[Key.MEMBER]).EmailIAI.ToString();
			}
			else if (base.Session[Key.LOGIN_TYPE].ToString() == Key.TUTOR)
			{
				id = ((User)base.Session[Key.TUTOR]).Id.ToString();
			}
			else
			{
				id = ((User)base.Session[Key.REVIEWER]).Id.ToString();
			}
			IndexViewModel indexViewModel = new IndexViewModel();
			indexViewModel.Request = base.Request;
			indexViewModel.Notifications = (from x in notificationRepository.Get((Notification x) => x.To == id)
											orderby x.SendOn descending
											select x).ToList();
			IndexViewModel data = indexViewModel;
			return View("Index", data);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Tutor")]
		public ActionResult DetailTutor(int id)
		{
			return DetailTutorReviewerMember(id);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Reviewer")]
		public ActionResult DetailReviewer(int id)
		{
			return DetailTutorReviewerMember(id);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Member")]
		public ActionResult DetailMember(int id)
		{
			return DetailTutorReviewerMember(id);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Tutor|Reviewer|Member")]
		public ActionResult DetailTutorReviewerMember(int id)
		{
			Notification i = notificationRepository.Find(id);
			i.ReadOn = DateTime.Now;
			notificationRepository.Update(i);
			var notif1 = new
			{
				From = GetContext(i.Subject),
				Subject = i.Subject,
				SendOn = i.SendOn.ToString("dd MMMM yyyy"),
				Content = HttpUtility.HtmlDecode(i.Content)
			};
			return ResponseJson("success", JsonSerialize(notif1));
		}

		private string GetContext(string subject)
		{
			if (subject == "Pembuatan Soal")
			{
				return "Pembuat soal";
			}
			if (subject == "Review Soal")
			{
				return "Reviewer";
			}
			if (!subject.StartsWith("Jadwal"))
			{
				switch (subject)
				{
					case "Hasil Ujian":
					case "Status Penerimaan Dokumen":
					case "Status Penerimaan Ujian":
						break;
					default:
						return "";
				}
			}
			return "Admin sertifikasi";
		}
	}
}