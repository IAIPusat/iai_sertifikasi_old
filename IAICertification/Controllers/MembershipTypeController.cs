using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.MembershipType;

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
			if (base.ModelState.IsValid && data.Ids.Where((KeyValuePair<int, bool> t) => t.Value).Count() > 0)
			{
				base.Session[Key.MEMBERSHIP_TYPE_IDS] = data.Ids.Where((KeyValuePair<int, bool> t) => t.Value).ToDictionary((KeyValuePair<int, bool> t) => t.Key, (KeyValuePair<int, bool> t) => t.Value);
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
		public ActionResult Create(MembershipType data)
		{
			if (IsExists(data.Name))
			{
				return ResponseJson("error", "Jenis kepesertaan " + data.Name + " sudah ada");
			}
			membershipTypeRepository.Add(data);
			return ResponseJson("successAndRedirect", "Jenis kepesertaan telah disimpan", base.Url.Action("Index"));
		}

		[AuthorizeUser(Type = "Admin")]
		public bool IsExists(string name, int id = -1)
		{
			return membershipTypeRepository.Get((MembershipType x) => x.Name == name && x.ParentId == null && ((id == -1) ? true : (x.Id != id))).Count() > 0;
		}

		[AuthorizeUser(Type = "Admin")]
		public ActionResult Edit()
		{
			if (base.Session[Key.MEMBERSHIP_TYPE_IDS] != null)
			{
				Dictionary<int, bool> ids = (Dictionary<int, bool>)base.Session[Key.MEMBERSHIP_TYPE_IDS];
				IndexViewModel data = new IndexViewModel
				{
					MembershipTypes = membershipTypeRepository.Get(ids.Select((KeyValuePair<int, bool> x) => x.Key).ToList())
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
			{
				return ResponseJson("error", "Jenis kepesertaan " + data.Name + " sudah ada");
			}
			MembershipType type = membershipTypeRepository.Find(data.Id);
			type.Name = data.Name;
			type.Description = data.Description;
			foreach (MembershipType item in type.MembershipType1.ToList())
			{
				if (data.MembershipType1.Where((MembershipType x) => x.Id == item.Id).Count() <= 0)
				{
					membershipTypeRepository.Delete(item);
					continue;
				}
				MembershipType temp = data.MembershipType1.Where((MembershipType x) => x.Id == item.Id).FirstOrDefault();
				item.Name = temp.Name;
				item.Description = temp.Description;
			}
			foreach (MembershipType item2 in data.MembershipType1.ToList())
			{
				if (type.MembershipType1.Where((MembershipType x) => x.Id == item2.Id).Count() <= 0)
				{
					type.MembershipType1.Add(item2);
				}
			}
			membershipTypeRepository.Update(type);
			return ResponseJson("successAndRedirect", "Jenis kepesertaan telah diubah", base.Url.Action("Index"));
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult Delete(IndexViewModel data)
		{
			int error = 0;
			if (base.ModelState.IsValid && data.Ids.Where((KeyValuePair<int, bool> t) => t.Value).Count() > 0)
			{
				Dictionary<int, bool> ids = data.Ids.Where((KeyValuePair<int, bool> t) => t.Value).ToDictionary((KeyValuePair<int, bool> t) => t.Key, (KeyValuePair<int, bool> t) => t.Value);
				foreach (KeyValuePair<int, bool> item in ids)
				{
					MembershipType type = membershipTypeRepository.Find(item.Key);
					if (type.Removable == -1)
					{
						continue;
					}
					foreach (MembershipType item2 in type.MembershipType1.ToList())
					{
						if (item2.Removable != -1)
						{
							error = ((error == 0) ? membershipTypeRepository.Delete(item2) : error);
						}
					}
					error = ((error == 0) ? membershipTypeRepository.Delete(type) : error);
				}
			}
			if (error == 0)
			{
				return ResponseJson("successAndRedirect", "Jenis kepesertaan telah dihapus", base.Url.Action("Index"));
			}
			return ResponseJson("warningAndRedirect", "Beberapa jenis kepesertaan tidak dapat dihapus karena sedang digunakan", base.Url.Action("Index"));
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult GetByCertification(int id)
		{
			List<MembershipType> membershipTypes = (from x in membershipTypeRepository.Get()
													where x.CertificationMembershipTypes.Where((CertificationMembershipType y) => y.CertificationId == id).Count() > 0
													select x).ToList();
			membershipTypes = membershipTypes.Select((MembershipType x) => new MembershipType
			{
				Description = x.Description,
				Id = x.Id,
				Name = x.Name
			}).ToList();
			return ResponseJson("select", JsonSerialize(membershipTypes));
		}
	}
}