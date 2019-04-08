using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.MembershipStatus;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace IAICertification.Controllers
{
    public class MembershipStatusController : BaseController
    {
        private MembershipStatusRepository membershipStatusRepository;

        public MembershipStatusController()
        {
            membershipStatusRepository = MembershipStatusRepository.GetInstance();
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult Index()
        {
            IndexViewModel data = new IndexViewModel
            {
                MembershipStatuses = membershipStatusRepository.Get()
            };

            return View(data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Index(IndexViewModel data)
        {
            if (ModelState.IsValid)
            {
                if (data.Ids.Where(t => t.Value).Count() > 0)
                {
                    Session[Key.MEMBERSHIP_STATUS_IDS] = data.Ids.Where(t => t.Value)
                                        .ToDictionary(t => t.Key, t => t.Value);
                    return ResponseJson("redirect", Url.Action("Edit"));
                }
            };

            return ResponseJson("redirect", Url.Action("Index"));
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Create(MembershipStatu data)
        {
            if (IsExists(data.Name, data.Count))
                return ResponseJson("error", "Status kepesertaan dengan nama " + data.Name + " atau jumlah perulangan " + data.Count + " kali sudah ada");

            membershipStatusRepository.Add(data);
            return ResponseJson("successAndRedirect", "Status kepesertaan telah disimpan", Url.Action("Index"));
        }

        [AuthorizeUser(Type = "Admin")]
        public bool IsExists(string name, int count, int id = -1)
        {
            var temp = membershipStatusRepository.Get()
                .Where(ms => (ms.Name.ToLower() == name.ToLower() || ms.Count == count) && (id == -1 ? true : ms.Id != id)).ToList();

            return membershipStatusRepository
                .Get(x => (x.Name.ToLower() == name.ToLower() || x.Count == count) && (id == -1 ? true : x.Id != id))
                .Count() > 0;
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult Edit()
        {
            if (Session[Key.MEMBERSHIP_STATUS_IDS] != null)
            {
                Dictionary<int, bool> ids = (Dictionary<int, bool>)Session[Key.MEMBERSHIP_STATUS_IDS];
                IndexViewModel data = new IndexViewModel()
                {
                    MembershipStatuses = membershipStatusRepository.Get(ids.Select(x => x.Key).ToList())
                };

                return View(data);
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Edit(MembershipStatu data)
        {
            if (IsExists(data.Name, data.Count, data.Id))
                return ResponseJson("error", "Status kepesertaan dengan nama " + data.Name + " atau jumlah perulangan " + data.Count + " kali sudah ada");

            MembershipStatu status = membershipStatusRepository.Find(data.Id);
            status.Name = data.Name;
            status.Count = data.Count;
            status.Description = data.Description;

            membershipStatusRepository.Update(status);
            return ResponseJson("successAndRedirect", "Status kepesertaan telah diubah", Url.Action("Index"));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Delete(IndexViewModel data)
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
                        MembershipStatu t = membershipStatusRepository.Find(item.Key);

                        if (t.Removable != -1)
                        {
                            membershipStatusRepository.Delete(t);
                        }
                    }
                }
            };

            return ResponseJson("successAndRedirect", "Status kepesertaan telah dihapus", Url.Action("Index"));
        }
    }
}