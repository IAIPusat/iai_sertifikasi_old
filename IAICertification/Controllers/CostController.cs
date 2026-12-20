// IAICertification, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null
// IAICertification.Controllers.CostController
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Controllers;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.Cost;

public class CostController : BaseController
{
	private DocumentTypeRepository documentTypeRepository;

	private CostRepository costRepository;

	private CourseRepository courseRepository;

	private MembershipStatusRepository memberStatusRepository;

	private MembershipTypeRepository memberTypeRepository;

	private CertificationRepository certificationRepository;

	private PacketCostRepository packetCostRepository;

	public CostController()
	{
		documentTypeRepository = DocumentTypeRepository.GetInstance();
		costRepository = CostRepository.GetInstance();
		courseRepository = CourseRepository.GetInstance();
		memberStatusRepository = MembershipStatusRepository.GetInstance();
		memberTypeRepository = MembershipTypeRepository.GetInstance();
		certificationRepository = CertificationRepository.GetInstance();
		packetCostRepository = PacketCostRepository.GetInstance();
	}

	[AuthorizeUser(Type = "Admin")]
	public ActionResult Index()
	{
		IndexViewModel data = new IndexViewModel
		{
			Costs = packetCostRepository.Get()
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
			base.Session[Key.COST_IDS] = data.Ids.Where((KeyValuePair<int, bool> t) => t.Value).ToDictionary((KeyValuePair<int, bool> t) => t.Key, (KeyValuePair<int, bool> t) => t.Value);
			return ResponseJson("redirect", base.Url.Action("Edit"));
		}
		return ResponseJson("redirect", base.Url.Action("Index"));
	}

	[AuthorizeUser(Type = "Admin")]
	public ActionResult Create()
	{
		CreateViewModel data = new CreateViewModel
		{
			Courses = courseRepository.Get(),
			MembershipStatus = memberStatusRepository.Get(),
			MembershipType = memberTypeRepository.Get(),
			Certifications = certificationRepository.Get()
		};
		return View(data);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Admin")]
	public ActionResult Create(PacketCost data)
	{
		Certification certification = certificationRepository.Find(data.CertificationId);
		if (IsExists(data.CertificationId, data.ValidFrom))
		{
			return ResponseJson("error", "Biaya sertifikasi " + certification.Name + " sudah ada dan masi aktif");
		}
		if (certification != null && (certification == null || !certification.ValidTo.HasValue || !data.ValidTo.HasValue || !(data.ValidTo > certification.ValidTo)) && (certification == null || !(certification.ValidFrom > data.ValidFrom)))
		{
			if (certification != null && certification.ValidTo.HasValue)
			{
				DateTime validFrom = data.ValidFrom;
				DateTime? validTo = certification.ValidTo;
				if (validFrom > validTo)
				{
					goto IL_00f9;
				}
			}
			packetCostRepository.Add(data);
			return ResponseJson("successAndRedirect", "Biaya Sertifikasi telah disimpan", base.Url.Action("Index"));
		}
		goto IL_00f9;
	IL_00f9:
		return ResponseJson("error", "Masa aktif biaya melebihi masa aktif sertifikasi yang dipilih");
	}

	[AuthorizeUser(Type = "Admin")]
	public bool IsExists(int CertificationId, DateTime StartDate)
	{
		return packetCostRepository.Get((PacketCost x) => x.CertificationId == CertificationId && (x.ValidTo == null || x.ValidTo >= StartDate)).Count() > 0;
	}

	[AuthorizeUser(Type = "Admin")]
	public bool IsExistsForEdit(PacketCost data)
	{
		return packetCostRepository.Get((PacketCost x) => x.Id != data.Id && x.CertificationId == data.CertificationId && (x.ValidTo == null || (x.ValidTo >= data.ValidFrom && x.ValidFrom <= data.ValidTo))).Count() > 0;
	}

	[AuthorizeUser(Type = "Admin")]
	public ActionResult Edit()
	{
		if (base.Session[Key.COST_IDS] != null)
		{
			Dictionary<int, bool> ids = (Dictionary<int, bool>)base.Session[Key.COST_IDS];
			List<PacketCost> packetCost = packetCostRepository.Get(ids.Select((KeyValuePair<int, bool> x) => x.Key).ToList());
			EditViewModel data = new EditViewModel
			{
				PacketCosts = packetCost,
				MembershipStatus = memberStatusRepository.Get(),
				Certifications = certificationRepository.Get()
			};
			return View(data);
		}
		return RedirectToAction("Index");
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Admin")]
	public ActionResult Edit(PacketCost data)
	{
		Certification certification = certificationRepository.Find(data.CertificationId);
		if (IsExistsForEdit(data))
		{
			return ResponseJson("error", "Biaya sertifikasi " + certification.Name + " sudah ada dan masi aktif");
		}
		if (certification != null && (certification == null || !certification.ValidTo.HasValue || !data.ValidTo.HasValue || !(data.ValidTo > certification.ValidTo)) && (certification == null || !(certification.ValidFrom > data.ValidFrom)))
		{
			if (certification != null && certification.ValidTo.HasValue)
			{
				DateTime validFrom = data.ValidFrom;
				DateTime? validTo = certification.ValidTo;
				if (validFrom > validTo)
				{
					goto IL_00f0;
				}
			}
			PacketCost pc = packetCostRepository.Find(data.Id);
			pc.CertificationId = data.CertificationId;
			pc.ValidFrom = data.ValidFrom;
			pc.ValidTo = data.ValidTo;
			foreach (PacketCostDetail item4 in pc.PacketCostDetails.ToList())
			{
				if (data.PacketCostDetails.Where((PacketCostDetail x) => x.PacketCostId == item4.PacketCostId && x.MembershipTypeId == item4.MembershipTypeId).Count() <= 0)
				{
					pc.PacketCostDetails.Remove(item4);
					packetCostRepository.RemoveDetail(item4);
					continue;
				}
				PacketCostDetail detail = data.PacketCostDetails.Where((PacketCostDetail x) => x.PacketCostId == item4.PacketCostId && x.MembershipTypeId == item4.MembershipTypeId).FirstOrDefault();
				item4.MembershipTypeId = detail.MembershipTypeId;
				item4.Amount = detail.Amount;
			}
			foreach (Cost item3 in pc.Costs.ToList())
			{
				if (data.Costs.Where((Cost x) => x.Id == item3.Id).Count() <= 0)
				{
					pc.Costs.Remove(item3);
					costRepository.Delete(item3);
					continue;
				}
				Cost temp = data.Costs.Where((Cost x) => x.Id == item3.Id).FirstOrDefault();
				item3.CourseId = temp.CourseId;
				item3.MembershipStatusId = temp.MembershipStatusId;
				item3.MembershipTypeId = temp.MembershipTypeId;
				item3.Amount = temp.Amount;
			}
			foreach (Cost item2 in data.Costs.ToList())
			{
				if (pc.Costs.Where((Cost x) => x.Id == item2.Id).Count() <= 0)
				{
					pc.Costs.Add(item2);
				}
			}
			foreach (PacketCostDetail item in data.PacketCostDetails.ToList())
			{
				if (pc.PacketCostDetails.Where((PacketCostDetail x) => x.PacketCostId == item.PacketCostId && x.MembershipTypeId == item.MembershipTypeId).Count() <= 0)
				{
					pc.PacketCostDetails.Add(item);
				}
			}
			packetCostRepository.Update(pc);
			return ResponseJson("successAndRedirect", "Biaya Sertifikasi telah diubah", base.Url.Action("Index"));
		}
		goto IL_00f0;
	IL_00f0:
		return ResponseJson("error", "Masa aktif biaya melebihi masa aktif sertifikasi yang dipilih");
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
				PacketCost pc = packetCostRepository.Find(item.Key);
				foreach (Cost c in pc.Costs.ToList())
				{
					costRepository.Delete(c);
				}
				foreach (PacketCostDetail pcd in pc.PacketCostDetails.ToList())
				{
					packetCostRepository.RemoveDetail(pcd);
				}
				packetCostRepository.Delete(pc);
			}
		}
		return ResponseJson("successAndRedirect", "Biaya Sertifikasi telah dihapus", base.Url.Action("Index"));
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Admin")]
	public ActionResult GetByCourse(int id = -1)
	{
		List<Cost> costs = (from x in costRepository.Get((Cost x) => x.CourseId == id && x.PacketCost.ValidFrom <= DateTime.Now && (x.PacketCost.ValidTo == null || x.PacketCost.ValidTo >= DateTime.Now))
							select new Cost
							{
								Course = new Course
								{
									Name = x.Course.Name
								},
								MembershipType = new MembershipType
								{
									Name = x.MembershipType.Name
								},
								MembershipStatu = new MembershipStatu
								{
									Name = x.MembershipStatu.Name
								},
								Amount = x.Amount
							}).ToList();
		return ResponseJson("success", JsonSerialize(costs));
	}
}
