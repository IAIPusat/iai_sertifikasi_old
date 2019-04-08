using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.MembershipType;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace IAICertification.Controllers
{
    public class MembershipTypeController : BaseController
    {
        private MembershipTypeRepository membershipTypeRepository;

        public MembershipTypeController()
        {
            membershipTypeRepository = MembershipTypeRepository.GetInstance();
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult Index()
        {
            IndexViewModel data = new IndexViewModel
            {
                MembershipTypes = membershipTypeRepository.Get()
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
                    Session[Key.MEMBERSHIP_TYPE_IDS] = data.Ids.Where(t => t.Value)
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
        public ActionResult Create(MembershipType data)
        {
            if (IsExists(data.Name))
                return ResponseJson("error", "Jenis kepesertaan " + data.Name + " sudah ada");

            membershipTypeRepository.Add(data);
            return ResponseJson("successAndRedirect", "Jenis kepesertaan telah disimpan", Url.Action("Index"));
        }

        [AuthorizeUser(Type = "Admin")]
        public bool IsExists(string name, int id = -1)
        {
            return membershipTypeRepository
                .Get(x => x.Name == name && x.ParentId == null && (id == -1 ? true : x.Id != id))
                .Count() > 0;
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult Edit()
        {
            if (Session[Key.MEMBERSHIP_TYPE_IDS] != null)
            {
                Dictionary<int, bool> ids = (Dictionary<int, bool>)Session[Key.MEMBERSHIP_TYPE_IDS];
                IndexViewModel data = new IndexViewModel()
                {
                    MembershipTypes = membershipTypeRepository.Get(ids.Select(x => x.Key).ToList())
                };

                return View(data);
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Edit(MembershipType data)
        {
            if (IsExists(data.Name, data.Id))
                return ResponseJson("error", "Jenis kepesertaan " + data.Name + " sudah ada");

            MembershipType type = membershipTypeRepository.Find(data.Id);
            type.Name = data.Name;
            type.Description = data.Description;

            foreach (var item in type.MembershipType1.ToList())
            {
                if (data.MembershipType1.Where(x => x.Id == item.Id).Count() <= 0)
                    membershipTypeRepository.Delete(item);
                else
                {
                    MembershipType temp = data.MembershipType1.Where(x => x.Id == item.Id).FirstOrDefault();

                    item.Name = temp.Name;
                    item.Description = temp.Description;
                }
            }

            foreach (var item in data.MembershipType1.ToList())
            {
                if (type.MembershipType1.Where(x => x.Id == item.Id).Count() <= 0)
                    type.MembershipType1.Add(item);
            }

            membershipTypeRepository.Update(type);
            return ResponseJson("successAndRedirect", "Jenis kepesertaan telah diubah", Url.Action("Index"));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Delete(IndexViewModel data)
        {
            int error = 0;

            if (ModelState.IsValid)
            {
                if (data.Ids.Where(t => t.Value).Count() > 0)
                {
                    Dictionary<int, bool> ids =
                        data.Ids.Where(t => t.Value)
                            .ToDictionary(t => t.Key, t => t.Value);

                    foreach (var item in ids)
                    {
                        MembershipType type = membershipTypeRepository.Find(item.Key);

                        if (type.Removable != -1)
                        {
                            foreach (var item1 in type.MembershipType1.ToList())
                            {
                                if (item1.Removable != -1)
                                    error = (error == 0 ? membershipTypeRepository.Delete(item1) : error);
                            }

                            error = (error == 0 ? membershipTypeRepository.Delete(type) : error);
                        }

                    }
                }
            };

            if (error == 0)
                return ResponseJson("successAndRedirect", "Jenis kepesertaan telah dihapus", Url.Action("Index"));
            else
                return ResponseJson("warningAndRedirect", "Beberapa jenis kepesertaan tidak dapat dihapus karena sedang digunakan", Url.Action("Index"));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult GetByCertification(int id)
        {
            List<MembershipType> membershipTypes = membershipTypeRepository.Get()
                .Where(x => x.CertificationMembershipTypes.Where(y => y.CertificationId == id).Count() > 0)
                .ToList();

            membershipTypes = (from x in membershipTypes
                               select new MembershipType
                               {
                                   Description = x.Description,
                                   Id = x.Id,
                                   Name = x.Name,
                               }).ToList();

            return ResponseJson("select", JsonSerialize(membershipTypes));
        }
    }
}