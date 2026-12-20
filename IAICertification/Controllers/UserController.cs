using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Extensions;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.User;

namespace IAICertification.Controllers
{

	public class UserController : BaseController
	{
		private UserRoleRepository userRoleRepository;

		private UserRepository userRepository;

		private AccessRepository accessRepository;

		public UserController()
		{
			userRoleRepository = UserRoleRepository.GetInstance();
			userRepository = UserRepository.GetInstance();
			accessRepository = AccessRepository.GetInstance();
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult GetDefaultPasswordAdmin()
		{
			return GetDefaultPasswordAdminTutorReviewer();
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Tutor")]
		public ActionResult GetDefaultPasswordTutor()
		{
			return GetDefaultPasswordAdminTutorReviewer();
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Reviewer")]
		public ActionResult GetDefaultPasswordReviewer()
		{
			return GetDefaultPasswordAdminTutorReviewer();
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin|Tutor|Reviewer")]
		public ActionResult GetDefaultPasswordAdminTutorReviewer()
		{
			base.Session[Key.RESET_PASSWORD] = Guid.NewGuid().ToString();
			return ResponseJson("success", (string)base.Session[Key.RESET_PASSWORD]);
		}

		[AuthorizeUser(Type = "Admin")]
		public ActionResult Management()
		{
			ManagementViewModel managementViewModel = new ManagementViewModel();
			managementViewModel.Users = userRepository.Get((User x) => x.UserRole.Name.ToLower() == "admin").ToList();
			ManagementViewModel data = managementViewModel;
			return View(data);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult Management(ManagementViewModel data)
		{
			if (base.ModelState.IsValid && data.Ids.Where((KeyValuePair<int, bool> t) => t.Value).Count() > 0)
			{
				base.Session[Key.ADMIN_IDS] = data.Ids.Where((KeyValuePair<int, bool> t) => t.Value).ToDictionary((KeyValuePair<int, bool> t) => t.Key, (KeyValuePair<int, bool> t) => t.Value);
				return ResponseJson("redirect", base.Url.Action("Update"));
			}
			return ResponseJson("redirect", base.Url.Action("Management"));
		}

		[AuthorizeUser(Type = "Admin")]
		public ActionResult Add()
		{
			CreateViewModel createViewModel = new CreateViewModel();
			createViewModel.Menus = userRoleRepository.GetTypes((UserType x) => x.Name.ToLower() == "admin").FirstOrDefault().Menus.ToList();
			createViewModel.Accesses = accessRepository.Get();
			CreateViewModel data = createViewModel;
			return View(data);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult Add(User user)
		{
			user.Password = user.Password.ToMD5();
			user.UserRoleId = userRoleRepository.Get((UserRole x) => x.Name.ToLower() == "admin").FirstOrDefault().Id;
			user.BirthPlace = "";
			user.BirthDate = DateTime.Now;
			user.IdentityCardNumber = "";
			user.Gender = "";
			user.ProfilePhoto = "";
			userRepository.Add(user);
			return ResponseJson("successAndRedirect", "Admin telah disimpan", base.Url.Action("Management"));
		}

		[AuthorizeUser(Type = "Admin")]
		public ActionResult Update()
		{
			if (base.Session[Key.ADMIN_IDS] != null)
			{
				Dictionary<int, bool> ids = (Dictionary<int, bool>)base.Session[Key.ADMIN_IDS];
				EditViewModel editViewModel = new EditViewModel();
				editViewModel.Users = (from x in userRepository.Get()
									   where ids.Select((KeyValuePair<int, bool> y) => y.Key).ToList().Contains(x.Id)
									   select x).ToList();
				editViewModel.Menus = userRoleRepository.GetTypes((UserType x) => x.Name.ToLower() == "admin").FirstOrDefault().Menus.ToList();
				editViewModel.Accesses = accessRepository.Get();
				EditViewModel data = editViewModel;
				return View(data);
			}
			return RedirectToAction("Management");
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult Update(User user)
		{
			User temp = userRepository.Find(user.Id);
			temp.Username = user.Username;
			temp.Email = user.Email;
			temp.Password = ((user.Password == null || user.Password == "") ? temp.Password : user.Password.ToMD5());
			userRepository.DeleteMenuAccesses(temp.UserMenuAccesses.ToList());
			temp.UserMenuAccesses = user.UserMenuAccesses;
			userRepository.Update(temp);
			return ResponseJson("successAndRedirect", "Admin telah diubah", base.Url.Action("Management"));
		}

		[AuthorizeUser(Type = "Admin")]
		public ActionResult ChangePassword()
		{
			return View();
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult ChangePassword(ChangePasswordPostViewModel data)
		{
			User u = (User)base.Session[Key.ADMIN];
			if (!data.OldPassword.EqualsMD5(u.Password))
			{
				return ResponseJson("error", "Password tidak berhasil diubah");
			}
			User temp = userRepository.Find(u.Id);
			temp.Password = data.NewPassword.ToMD5();
			userRepository.Update(temp);
			return ResponseJson("successAndRedirect", "Password berhasil diubah", base.Url.Action("ChangePassword"));
		}

		[AuthorizeUser(Type = "Admin")]
		public ActionResult Remove(ManagementViewModel data)
		{
			if (base.ModelState.IsValid && data.Ids.Where((KeyValuePair<int, bool> t) => t.Value).Count() > 0)
			{
				Dictionary<int, bool> ids = data.Ids.Where((KeyValuePair<int, bool> t) => t.Value).ToDictionary((KeyValuePair<int, bool> t) => t.Key, (KeyValuePair<int, bool> t) => t.Value);
				foreach (KeyValuePair<int, bool> item in ids)
				{
					User t2 = userRepository.Find(item.Key);
					userRepository.DeleteMenuAccesses(t2.UserMenuAccesses.ToList());
					userRepository.Delete(t2);
				}
			}
			return ResponseJson("successAndRedirect", "Admin telah dihapus", base.Url.Action("Management"));
		}
	}
}