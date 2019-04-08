using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Extensions;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.User;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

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
        [AuthorizeUser(Type = "Admin|Tutor|Reviewer")]
        public ActionResult GetDefaultPassword()
        {
            Session[Key.RESET_PASSWORD] = Guid.NewGuid().ToString();

            return ResponseJson("success", (string)Session[Key.RESET_PASSWORD]);
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult Management()
        {
            ManagementViewModel data = new ManagementViewModel
            {
                Users = userRepository.Get(x => x.UserRole.Name.ToLower() == "admin").ToList()
            };

            return View(data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Management(ManagementViewModel data)
        {
            if (ModelState.IsValid)
            {
                if (data.Ids.Where(t => t.Value).Count() > 0)
                {
                    Session[Key.ADMIN_IDS] = data.Ids.Where(t => t.Value)
                                        .ToDictionary(t => t.Key, t => t.Value);
                    return ResponseJson("redirect", Url.Action("Update"));
                }
            };

            return ResponseJson("redirect", Url.Action("Management"));
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult Add()
        {
            CreateViewModel data = new CreateViewModel
            {
                Menus = userRoleRepository.GetTypes(x => x.Name.ToLower() == "admin").FirstOrDefault().Menus.ToList(),
                Accesses = accessRepository.Get()
            };
            
            return View(data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Add(Models.User user)
        {
            user.Password = user.Password.ToMD5();
            user.UserRoleId = userRoleRepository.Get(x => x.Name.ToLower() == "admin").FirstOrDefault().Id;
            user.BirthPlace = "";
            user.BirthDate = DateTime.Now;
            user.IdentityCardNumber = "";
            user.Gender = "";
            user.ProfilePhoto = "";
            userRepository.Add(user);

            return ResponseJson("successAndRedirect", "Admin telah disimpan", Url.Action("Management"));
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult Update()
        {
            if (Session[Key.ADMIN_IDS] != null)
            {
                Dictionary<int, bool> ids = (Dictionary<int, bool>)Session[Key.ADMIN_IDS];
                EditViewModel data = new EditViewModel()
                {
                    Users = userRepository.Get().Where(x => ids.Select(y => y.Key).ToList().Contains(x.Id)).ToList(),
                    Menus = userRoleRepository.GetTypes(x => x.Name.ToLower() == "admin").FirstOrDefault().Menus.ToList(),
                    Accesses = accessRepository.Get()
                };

                return View(data);
            }

            return RedirectToAction("Management");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Update(Models.User user)
        {
            Models.User temp = userRepository.Find(user.Id);
            temp.Username = user.Username;
            temp.Email = user.Email;
            temp.Password = user.Password == null || user.Password == "" ? temp.Password : user.Password.ToMD5();

            userRepository.DeleteMenuAccesses(temp.UserMenuAccesses.ToList());
            temp.UserMenuAccesses = user.UserMenuAccesses;

            userRepository.Update(temp);

            return ResponseJson("successAndRedirect", "Admin telah diubah", Url.Action("Management"));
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
            User u = (User)Session[Key.ADMIN];

            if (!data.OldPassword.EqualsMD5(u.Password))
            {
                return ResponseJson("error", "Password tidak berhasil diubah");
            }

            User temp = userRepository.Find(u.Id);
            temp.Password = data.NewPassword.ToMD5();
            userRepository.Update(temp);

            return ResponseJson("successAndRedirect", "Password berhasil diubah", Url.Action("ChangePassword"));
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult Remove(ManagementViewModel data)
        {
            if (ModelState.IsValid)
            {
                if (data.Ids.Where(t => t.Value).Count() > 0)
                {
                    Dictionary<int, bool> ids =
                        data.Ids.Where(t => t.Value)
                            .ToDictionary(t => t.Key, t => t.Value);

                    foreach (var item in ids)
                    {
                        Models.User t = userRepository.Find(item.Key);

                        userRepository.DeleteMenuAccesses(t.UserMenuAccesses.ToList());
                        userRepository.Delete(t);
                    }
                }
            };

            return ResponseJson("successAndRedirect", "Admin telah dihapus", Url.Action("Management"));
        }
    }
}