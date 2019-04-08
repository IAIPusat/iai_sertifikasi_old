using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.Period;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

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
            if (ModelState.IsValid)
            {
                if (data.Ids.Where(t => t.Value).Count() > 0)
                {
                    Session[Key.PERIOD_IDS] = data.Ids.Where(t => t.Value)
                                        .ToDictionary(t => t.Key, t => t.Value);
                    return ResponseJson("redirect", Url.Action("Edit"));
                }
            };

            return ResponseJson("redirect", Url.Action("Index"));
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
                return ResponseJson("error", "Periode yang dibuat berbenturan masa berjalan dengan periode yang sudah ada");

            Certification c = certificationRepository.Find(data.CertificationId);
            if (c == null || (c != null && c.ValidTo.HasValue && data.EndDate > c.ValidTo) || (c != null && c.ValidFrom > data.StartDate))
                return ResponseJson("error", "Masa aktif periode melebihi masa aktif sertifikasi yang dipilih");

            periodRepository.Add(data);
            return ResponseJson("successAndRedirect", "Periode telah disimpan", Url.Action("Index"));
        }

        public bool IsExists(Period data)
        {
            List<Period> periods = periodRepository.Get(x => x.CertificationId == data.CertificationId
                                        && ((data.StartDate >= x.StartDate && data.StartDate <= x.EndDate)
                                            || (data.EndDate >= x.StartDate && data.EndDate <= x.EndDate)
                                            || (x.StartDate >= data.StartDate && x.StartDate <= data.EndDate)
                                            || (x.EndDate >= data.StartDate && x.EndDate <= data.EndDate)))
                                   .ToList();

            return periods.Count() > 0;
        }

        public bool IsExists(Period data, int id)
        {
            List<Period> periods = periodRepository.Get(x => x.Id != id && (x.CertificationId == data.CertificationId
                                        && ((data.StartDate >= x.StartDate && data.StartDate <= x.EndDate)
                                            || (data.EndDate >= x.StartDate && data.EndDate <= x.EndDate)
                                            || (x.StartDate >= data.StartDate && x.StartDate <= data.EndDate)
                                            || (x.EndDate >= data.StartDate && x.EndDate <= data.EndDate))))
                                   .ToList();

            return periods.Count() > 0;
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult Edit()
        {
            if (Session[Key.PERIOD_IDS] != null)
            {
                Dictionary<int, bool> ids = (Dictionary<int, bool>)Session[Key.PERIOD_IDS];
                IndexViewModel data = new IndexViewModel()
                {
                    Periods = periodRepository.Get(ids.Select(x => x.Key).ToList()),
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
                return ResponseJson("error", "Periode yang dibuat berbenturan masa berjalan dengan periode yang sudah ada");

            Certification c = certificationRepository.Find(data.CertificationId);
            if (c == null || (c != null && c.ValidTo.HasValue && data.EndDate > c.ValidTo) || (c != null && c.ValidFrom > data.StartDate))
                return ResponseJson("error", "Masa aktif periode melebihi masa aktif sertifikasi yang dipilih");

            Period period = periodRepository.Find(data.Id);
            period.Certification = certificationRepository.Find(data.CertificationId);
            period.Description = data.Description;
            period.EndDate = data.EndDate;
            period.StartDate = data.StartDate;
            period.Name = data.Name;

            periodRepository.Update(period);
            return ResponseJson("successAndRedirect", "Periode telah diubah", Url.Action("Index"));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult GetByCertification(int id)
        {
            List<Period> periods = periodRepository.Get()
                .Where(x => x.CertificationId == id)
                .Select(x => new Period
                {
                    Description = x.Description,
                    EndDate = x.EndDate,
                    Id = x.Id,
                    Name = x.Name,
                    StartDate = x.StartDate
                })
                .ToList();

            return ResponseJson("select", JsonSerialize(periods));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult GetByCourse(int id)
        {
            List<Period> courses = periodRepository.Get()
                .Where(x => x.Certification.Courses.Where(y => y.Id == id).Count() > 0)
                .Select(x => new Period
                {
                    Description = x.Description,
                    EndDate = x.EndDate,
                    Id = x.Id,
                    Name = x.Name,
                    StartDate = x.StartDate
                })
                .ToList();

            return ResponseJson("select", JsonSerialize(courses));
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
                        periodRepository.Delete(periodRepository.Find(item.Key));
                    }
                }
            };

            return ResponseJson("successAndRedirect", "Periode telah dihapus", Url.Action("Index"));
        }
    }
}