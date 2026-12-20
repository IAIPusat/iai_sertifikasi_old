using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.Period;

namespace IAICertification.Controllers
{

	public class PeriodController : BaseController
	{
		private PeriodRepository periodRepository;

		private CertificationRepository certificationRepository;

		public PeriodController()
		{
			periodRepository = PeriodRepository.GetInstance();
			certificationRepository = CertificationRepository.GetInstance();
		}

		[AuthorizeUser(Type = "Admin")]
		public ActionResult Index()
		{
			IndexViewModel data = new IndexViewModel
			{
				Periods = periodRepository.Get()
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
				base.Session[Key.PERIOD_IDS] = data.Ids.Where((KeyValuePair<int, bool> t) => t.Value).ToDictionary((KeyValuePair<int, bool> t) => t.Key, (KeyValuePair<int, bool> t) => t.Value);
				return ResponseJson("redirect", base.Url.Action("Edit"));
			}
			return ResponseJson("redirect", base.Url.Action("Index"));
		}

		[AuthorizeUser(Type = "Admin")]
		public ActionResult Create()
		{
			CreateViewModel data = new CreateViewModel
			{
				Certifications = certificationRepository.Get()
			};
			return View(data);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult Create(Period data)
		{
			if (IsExists(data))
			{
				return ResponseJson("error", "Periode yang dibuat berbenturan masa berjalan dengan periode yang sudah ada");
			}
			Certification c = certificationRepository.Find(data.CertificationId);
			if (c != null)
			{
				if (c != null && c.ValidTo.HasValue)
				{
					DateTime endDate = data.EndDate;
					DateTime? validTo = c.ValidTo;
					if (endDate > validTo)
					{
						goto IL_0081;
					}
				}
				if (c == null || !(c.ValidFrom > data.StartDate))
				{
					periodRepository.Add(data);
					return ResponseJson("successAndRedirect", "Periode telah disimpan", base.Url.Action("Index"));
				}
			}
			goto IL_0081;
		IL_0081:
			return ResponseJson("error", "Masa aktif periode melebihi masa aktif sertifikasi yang dipilih");
		}

		public bool IsExists(Period data)
		{
			List<Period> periods = periodRepository.Get((Period x) => x.CertificationId == data.CertificationId && ((data.StartDate >= x.StartDate && data.StartDate <= x.EndDate) || (data.EndDate >= x.StartDate && data.EndDate <= x.EndDate) || (x.StartDate >= data.StartDate && x.StartDate <= data.EndDate) || (x.EndDate >= data.StartDate && x.EndDate <= data.EndDate))).ToList();
			return periods.Count() > 0;
		}

		public bool IsExists(Period data, int id)
		{
			List<Period> periods = periodRepository.Get((Period x) => x.Id != id && x.CertificationId == data.CertificationId && ((data.StartDate >= x.StartDate && data.StartDate <= x.EndDate) || (data.EndDate >= x.StartDate && data.EndDate <= x.EndDate) || (x.StartDate >= data.StartDate && x.StartDate <= data.EndDate) || (x.EndDate >= data.StartDate && x.EndDate <= data.EndDate))).ToList();
			return periods.Count() > 0;
		}

		[AuthorizeUser(Type = "Admin")]
		public ActionResult Edit()
		{
			if (base.Session[Key.PERIOD_IDS] != null)
			{
				Dictionary<int, bool> ids = (Dictionary<int, bool>)base.Session[Key.PERIOD_IDS];
				IndexViewModel data = new IndexViewModel
				{
					Periods = periodRepository.Get(ids.Select((KeyValuePair<int, bool> x) => x.Key).ToList()),
					Certifications = certificationRepository.Get()
				};
				return View(data);
			}
			return RedirectToAction("Index");
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult Edit(Period data)
		{
			if (IsExists(data, data.Id))
			{
				return ResponseJson("error", "Periode yang dibuat berbenturan masa berjalan dengan periode yang sudah ada");
			}
			Certification c = certificationRepository.Find(data.CertificationId);
			if (c != null)
			{
				if (c != null && c.ValidTo.HasValue)
				{
					DateTime endDate = data.EndDate;
					DateTime? validTo = c.ValidTo;
					if (endDate > validTo)
					{
						goto IL_0087;
					}
				}
				if (c == null || !(c.ValidFrom > data.StartDate))
				{
					Period period = periodRepository.Find(data.Id);
					period.Certification = certificationRepository.Find(data.CertificationId);
					period.Description = data.Description;
					period.EndDate = data.EndDate;
					period.StartDate = data.StartDate;
					period.Name = data.Name;
					periodRepository.Update(period);
					return ResponseJson("successAndRedirect", "Periode telah diubah", base.Url.Action("Index"));
				}
			}
			goto IL_0087;
		IL_0087:
			return ResponseJson("error", "Masa aktif periode melebihi masa aktif sertifikasi yang dipilih");
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult GetByCertification(int id)
		{
			var periods = periodRepository.DbSet().AsNoTracking()
				.Where(x => x.CertificationId == id)
				.OrderBy(x => x.StartDate)
				.Select(x => new { x.Id, x.Name })
				.ToList();
			return ResponseJson("select", JsonSerialize(periods));
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult GetByCourse(int id)
		{
			List<Period> courses = (from x in periodRepository.Get()
									where x.Certification.Courses.Where((Course y) => y.Id == id).Count() > 0
									select new Period
									{
										Description = x.Description,
										EndDate = x.EndDate,
										Id = x.Id,
										Name = x.Name,
										StartDate = x.StartDate
									}).ToList();
			return ResponseJson("select", JsonSerialize(courses));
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
					periodRepository.Delete(periodRepository.Find(item.Key));
				}
			}
			return ResponseJson("successAndRedirect", "Periode telah dihapus", base.Url.Action("Index"));
		}
	}
}
