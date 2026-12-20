using System;
using System.IO;
using System.Web.Mvc;
using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Models;

namespace IAICertification.Controllers
{
	public class ImageController : BaseController
	{
		[AuthorizeUser(Type = "Admin")]
		public User CurrUserAdmin()
		{
			return (User)base.Session[Key.ADMIN];
		}

		[AuthorizeUser(Type = "Member")]
		public User CurrUserMember()
		{
			return (Member)base.Session[Key.MEMBER];
		}

		[AuthorizeUser(Type = "Tutor")]
		public User CurrUserTutor()
		{
			return (User)base.Session[Key.TUTOR];
		}

		[AuthorizeUser(Type = "Reviewer")]
		public User CurrUserReviewer()
		{
			return (User)base.Session[Key.REVIEWER];
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult SaveAdmin(FormCollection data)
		{
			return SaveAdminMemberTutorReviewer(data, "Admin");
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Member")]
		public ActionResult SaveMember(FormCollection data)
		{
			return SaveAdminMemberTutorReviewer(data, "Member");
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Tutor")]
		public ActionResult SaveTutor(FormCollection data)
		{
			return SaveAdminMemberTutorReviewer(data, "Tutor");
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Reviewer")]
		public ActionResult SaveReviewer(FormCollection data)
		{
			return SaveAdminMemberTutorReviewer(data, "Reviewer");
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin|Member|Tutor|Reviewer")]
		public ActionResult SaveAdminMemberTutorReviewer(FormCollection data, string type)
		{
			string filePath = "";
			if (base.Request.Files["url"].FileName != "")
			{
				if (base.Request.Files["url"].ContentLength >= 4194304)
				{
					return ResponseJson("error", "Ukuran file melebihi 4 MB");
				}
				string ext = "";
				switch (type)
				{
					case "Admin":
						ext = CurrUserAdmin().Id.ToString();
						break;
					case "Member":
						ext = CurrUserAdmin().EmailIAI;
						break;
					case "Tutor":
						ext = CurrUserTutor().Id.ToString();
						break;
					case "Reviewer":
						ext = CurrUserReviewer().Id.ToString();
						break;
				}
				ext = ext + "\\" + DateTime.Now.Year + "\\";
				string path = AppDomain.CurrentDomain.BaseDirectory + "..\\Files\\" + ext;
				if (!Directory.Exists(path))
				{
					Directory.CreateDirectory(path);
				}
				string filename = Guid.NewGuid().ToString() + Path.GetExtension(base.Request.Files["url"].FileName);
				filePath = Path.Combine(path, filename);
				base.Request.Files["url"].SaveAs(filePath);
				base.Session["TEMP_PHOTO"] = ext.Replace("\\", "/") + filename;
				return ResponseJson("success", ext.Replace("\\", "/") + filename);
			}
			return ResponseJson("error", "");
		}

		[HttpPost]
		[AuthorizeUser(Type = "Admin|Member|Tutor|Reviewer")]
		public string CKEditorUpload(FormCollection data)
		{
			string filePath = "";
			if (base.Request.Files["upload"].FileName != "")
			{
				if (base.Request.Files["upload"].ContentLength >= 4194304)
				{
					return JsonSerialize(new
					{
						fileName = "",
						uploaded = "",
						url = ""
					});
				}
				string path = AppDomain.CurrentDomain.BaseDirectory + "..\\Files\\";
				if (!Directory.Exists(path))
				{
					Directory.CreateDirectory(path);
				}
				string filename = Guid.NewGuid().ToString() + Path.GetExtension(base.Request.Files["upload"].FileName);
				filePath = Path.Combine(path, filename);
				base.Request.Files["upload"].SaveAs(filePath);
				var obj = new
				{
					fileName = filename,
					uploaded = 1,
					url = base.Request.Url.ToString().Replace("/Image/CKEditorUpload", "") + "/Files/" + filename
				};
				return JsonSerialize(obj);
			}
			return JsonSerialize(new
			{
				fileName = "",
				uploaded = "",
				url = ""
			});
		}
	}
}