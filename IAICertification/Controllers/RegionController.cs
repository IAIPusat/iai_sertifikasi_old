using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.Region;
using IAICertification.WebServices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;

namespace IAICertification.Controllers
{
    public class RegionController : BaseController
    {
        private RegionRepository regionRepository;
        private ProvinceWebService provinceWebService;
        private CityWebService cityWebService;
        private RegionWebService regionWebService;

        public RegionController()
        {
            regionRepository = RegionRepository.GetInstance();
            provinceWebService = ProvinceWebService.GetInstance();
            cityWebService = CityWebService.GetInstance();
            regionWebService = RegionWebService.GetInstance();
        }

        [AuthorizeUser(Type = "Admin")]
        public async Task<ActionResult> Index()
        {
            IndexViewModel data = new IndexViewModel
            {
                Regions = await regionRepository.Get(Request)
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
                    Session[Key.REGION_IDS] = data.Ids.Where(t => t.Value)
                                        .ToDictionary(t => t.Key, t => t.Value);
                    return ResponseJson("redirect", Url.Action("Edit"));
                }
            };

            return ResponseJson("redirect", Url.Action("Index"));
        }

        [AuthorizeUser(Type = "Admin")]
        public async Task<ActionResult> Create()
        {
            CreateViewModel data = new CreateViewModel
            {
                Regions = (await regionWebService.GetRegion(Request)).Where(x => regionRepository.Find(x.Id) == null).ToList()
            };

            return View(data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Create(CreatePostViewModel data)
        {
            Region region = new Region
            {
                Id = data.Region.Id,
                TimeDiff = data.Region.TimeDiff,
                Locations = data.Region.Locations
            };

            regionRepository.Add(region);
            return ResponseJson("successAndRedirect", "Wilayah telah disimpan", Url.Action("Index"));
        }

        [AuthorizeUser(Type = "Admin")]
        public async Task<ActionResult> Edit()
        {
            if (Session[Key.REGION_IDS] != null)
            {
                Dictionary<int, bool> ids = (Dictionary<int, bool>)Session[Key.REGION_IDS];
                IndexViewModel data = new IndexViewModel
                {
                    Regions = await regionRepository.Get(Request, ids)
                };

                return View(data);
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Edit(CreatePostViewModel data)
        {
            Region region = regionRepository.Find(data.Region.Id);

            region.TimeDiff = data.Region.TimeDiff;

            foreach (var item in region.Locations.ToList())
            {
                if (data.Region.Locations.Where(x => x.Id == item.Id).Count() <= 0)
                {
                    regionRepository.RemoveLocation(item);
                }
                else
                {
                    Location loc = data.Region.Locations.Where(x => x.Id == item.Id).FirstOrDefault();
                    item.Name = loc.Name;
                    item.IpAddress = loc.IpAddress;
                    item.Description = loc.Description;
                }
            }

            foreach (var item in data.Region.Locations.ToList())
            {
                if (region.Locations.Where(x => x.Id == item.Id).Count() <= 0)
                {
                    region.Locations.Add(item);
                }
            }

            regionRepository.Update(region);
            return ResponseJson("successAndRedirect", "Wilayah telah diubah", Url.Action("Index"));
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
                        Region region = regionRepository.Find(item.Key);
                        regionRepository.RemoveLocations(region.Locations);
                        regionRepository.Delete(region);
                    }
                }
            };

            return ResponseJson("successAndRedirect", "Wilayah telah dihapus", Url.Action("Index"));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin|Tutor|Reviewer")]
        public async Task<ActionResult> GetProvice()
        {
            return ResponseJson("select", JsonSerialize(await provinceWebService.GetProvince(Request)));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin|Tutor|Reviewer")]
        public async Task<ActionResult> GetCity(int id)
        {
            return ResponseJson("select", JsonSerialize(await cityWebService.GetCity(Request, id)));
        }
    }
}