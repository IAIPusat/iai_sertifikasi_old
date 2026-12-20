using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.MembershipStatus;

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
			if (base.ModelState.IsValid && data.Ids.Where((KeyValuePair<int, bool> t) => t.Value).Count() > 0)
			{
				base.Session[Key.MEMBERSHIP_STATUS_IDS] = data.Ids.Where((KeyValuePair<int, bool> t) => t.Value).ToDictionary((KeyValuePair<int, bool> t) => t.Key, (KeyValuePair<int, bool> t) => t.Value);
				return ResponseJson("redirect", base.Url.Action("Edit"));
			}
			return ResponseJson("redirect", base.Url.Action("Index"));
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
			{
				return ResponseJson("error", "Status kepesertaan dengan nama " + data.Name + " atau jumlah perulangan " + data.Count + " kali sudah ada");
			}
			membershipStatusRepository.Add(data);
			return ResponseJson("successAndRedirect", "Status kepesertaan telah disimpan", base.Url.Action("Index"));
		}

		[AuthorizeUser(Type = "Admin")]
		public bool IsExists(string name, int count, int id = -1)
		{
			List<MembershipStatu> temp = (from ms in membershipStatusRepository.Get()
										  where (ms.Name.ToLower() == name.ToLower() || ms.Count == count) && (id == -1 || ms.Id != id)
										  select ms).ToList();
			return membershipStatusRepository.Get((MembershipStatu x) => (x.Name.ToLower() == name.ToLower() || x.Count == count) && ((id == -1) ? true : (x.Id != id))).Count() > 0;
		}

		[AuthorizeUser(Type = "Admin")]
		public ActionResult Edit()
		{
			if (base.Session[Key.MEMBERSHIP_STATUS_IDS] != null)
			{
				Dictionary<int, bool> ids = (Dictionary<int, bool>)base.Session[Key.MEMBERSHIP_STATUS_IDS];
				IndexViewModel data = new IndexViewModel
				{
					MembershipStatuses = membershipStatusRepository.Get(ids.Select((KeyValuePair<int, bool> x) => x.Key).ToList())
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
			{
				return ResponseJson("error", "Status kepesertaan dengan nama " + data.Name + " atau jumlah perulangan " + data.Count + " kali sudah ada");
			}
			MembershipStatu status = membershipStatusRepository.Find(data.Id);
			status.Name = data.Name;
			status.Count = data.Count;
			status.Description = data.Description;
			membershipStatusRepository.Update(status);
			return ResponseJson("successAndRedirect", "Status kepesertaan telah diubah", base.Url.Action("Index"));
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult Delete(IndexViewModel data)
		{
			if (base.ModelState.IsValid && data.Ids.Where((KeyValuePair<int, bool> t) => t.Value).Count() > 0)
			{
				Dictionary<int, bool> ids = data.Ids.Where((KeyValuePair<int, bool> t) => t.Value).ToDictionary((KeyValuePair<int, bool> t) => t.Key, (KeyValuePair<int, bool> t) => t.Value);
				foreach (KeyValuePair<int, bool> item in ids)
				{
					MembershipStatu t2 = membershipStatusRepository.Find(item.Key);
					if (t2.Removable != -1)
					{
						membershipStatusRepository.Delete(t2);
					}
				}
			}
			return ResponseJson("successAndRedirect", "Status kepesertaan telah dihapus", base.Url.Action("Index"));
		}
	}
}