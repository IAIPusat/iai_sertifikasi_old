using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Extensions;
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
                Users = userRepository.Get()
            };

            return View();
        }

        [HttpPost]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Management(ManagementViewModel data)
        {
            if (ModelState.IsValid)
            {
                if (data.Ids.Where(t => t.Value).Count() > 0)
                {
                    Session[Key.ADMIN_IDS] = data.Ids.Where(t => t.Value)
                                        .ToDictionary(t => t.Key, t => t.Value);
                    return ResponseJson("redirect", Url.Action("Edit"));
                }
            };

            return ResponseJson("redirect", Url.Action("Index"));
        }

        public ActionResult Create()
        {
            CreateViewModel data = new CreateViewModel
            {
                Menus = userRoleRepository.GetTypes(x => x.Name.ToLower() == "admin").FirstOrDefault().Menus.ToList(),
                Accesses = accessRepository.Get()
            };
            
            return View(data);
        }

        [HttpPost]
        public ActionResult Create(Models.User user)
        {
            user.Password = user.Password.ToMD5();
            userRepository.Add(user);

            return RedirectToAction("Management");
        }

        public ActionResult Edit()
        {
            if (Session[Key.ADMIN_IDS] != null)
            {
                Dictionary<int, bool> ids = (Dictionary<int, bool>)Session[Key.ADMIN_IDS];
                EditViewModel data = new EditViewModel()
                {
                    Users = userRepository.Get(ids.Select(x => x.Key).ToList()),
                    Menus = userRoleRepository.GetTypes(x => x.Name.ToLower() == "admin").FirstOrDefault().Menus.ToList(),
                    Accesses = accessRepository.Get()
                };

                return View(data);
            }

            return RedirectToAction("Management");

            EditViewModel data = new EditViewModel
            {
                User = userRepository.Find(id),
                Menus = userRoleRepository.GetTypes(x => x.Name.ToLower() == "admin").FirstOrDefault().Menus.ToList(),
                Accesses = accessRepository.Get()
            };

            return View(data);
        }

        [HttpPost]
        public ActionResult Edit(Models.User user)
        {
            Models.User temp = userRepository.Find(user.Id);
            temp.Username = user.Username;
            temp.Email = user.Email;
            temp.Password = user.Password == null || user.Password == "" ? temp.Password : user.Password.ToMD5();

            temp.UserMenuAccesses.Clear();
            temp.UserMenuAccesses = user.UserMenuAccesses;

            userRepository.Update(temp);

            return RedirectToAction("Management");
        }

        public ActionResult Delete(ManagementViewModel data)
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
                        
                        userRepository.Delete(t);
                    }
                }
            };

            return ResponseJson("successAndRedirect", "Status kepesertaan telah dihapus", Url.Action("Index"));
        }
    }
}