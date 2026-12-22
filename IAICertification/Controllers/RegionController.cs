using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.Region;
using IAICertification.WebServices;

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
			IndexViewModel indexViewModel = new IndexViewModel();
			IndexViewModel indexViewModel2 = indexViewModel;
			indexViewModel2.Regions = await regionRepository.Get(base.Request);
			return View(indexViewModel);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult Index(IndexViewModel data)
		{
			if (base.ModelState.IsValid && data.Ids.Where((KeyValuePair<int, bool> t) => t.Value).Count() > 0)
			{
				base.Session[Key.REGION_IDS] = data.Ids.Where((KeyValuePair<int, bool> t) => t.Value).ToDictionary((KeyValuePair<int, bool> t) => t.Key, (KeyValuePair<int, bool> t) => t.Value);
				return ResponseJson("redirect", base.Url.Action("Edit"));
			}
			return ResponseJson("redirect", base.Url.Action("Index"));
		}

		[AuthorizeUser(Type = "Admin")]
		public async Task<ActionResult> Create()
		{
			CreateViewModel createViewModel = new CreateViewModel();
			CreateViewModel createViewModel2 = createViewModel;
			IEnumerable<WebServiceRegion> source = (await regionWebService.GetRegion(base.Request)).Where((WebServiceRegion x) => regionRepository.Find(x.Id) == null);
			List<WebServiceRegion> regions = source.ToList();
			createViewModel2.Regions = regions;
			return View(createViewModel);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult Create(CreatePostViewModel data)
		{
			if (!ModelState.IsValid || data?.Region?.Locations == null || data.Region.Locations.Any(x => x.Quota < 0))
			{
				return ResponseJson("error", "Kuota lokasi harus berupa bilangan bulat nol atau lebih");
			}
			Region region = new Region
			{
				Id = data.Region.Id,
				TimeDiff = data.Region.TimeDiff,
				Locations = data.Region.Locations
			};
			regionRepository.Add(region);
			return ResponseJson("successAndRedirect", "Wilayah telah disimpan", base.Url.Action("Index"));
		}

		[AuthorizeUser(Type = "Admin")]
		public async Task<ActionResult> Edit()
		{
			if (base.Session[Key.REGION_IDS] != null)
			{
				Dictionary<int, bool> ids = (Dictionary<int, bool>)base.Session[Key.REGION_IDS];
				IndexViewModel indexViewModel = new IndexViewModel();
				IndexViewModel indexViewModel2 = indexViewModel;
				indexViewModel2.Regions = await regionRepository.Get(base.Request, ids);
				return View(indexViewModel);
			}
			return RedirectToAction("Index");
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult Edit(CreatePostViewModel data)
		{
			if (!ModelState.IsValid || data?.Region?.Locations == null || data.Region.Locations.Any(x => x.Quota < 0))
			{
				return ResponseJson("error", "Kuota lokasi harus berupa bilangan bulat nol atau lebih");
			}
			Region region = regionRepository.Find(data.Region.Id);
			region.TimeDiff = data.Region.TimeDiff;
			foreach (Location item in region.Locations.ToList())
			{
				if (data.Region.Locations.Where((Location x) => x.Id == item.Id).Count() <= 0)
				{
					regionRepository.RemoveLocation(item);
					continue;
				}
				Location loc = data.Region.Locations.Where((Location x) => x.Id == item.Id).FirstOrDefault();
				item.Name = loc.Name;
				item.IpAddress = loc.IpAddress;
				item.Description = loc.Description;
				if (loc.Quota.HasValue)
					item.Quota = loc.Quota;
			}
			foreach (Location item2 in data.Region.Locations.ToList())
			{
				if (region.Locations.Where((Location x) => x.Id == item2.Id).Count() <= 0)
				{
					region.Locations.Add(item2);
				}
			}
			regionRepository.Update(region);
			return ResponseJson("successAndRedirect", "Wilayah telah diubah", base.Url.Action("Index"));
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
					Region region = regionRepository.Find(item.Key);
					regionRepository.RemoveLocations(region.Locations);
					regionRepository.Delete(region);
				}
			}
			return ResponseJson("successAndRedirect", "Wilayah telah dihapus", base.Url.Action("Index"));
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public async Task<ActionResult> GetProviceAdmin()
		{
			return await GetProviceAdminTutorReviewer();
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Tutor")]
		public async Task<ActionResult> GetProviceTutor()
		{
			return await GetProviceAdminTutorReviewer();
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Reviewer")]
		public async Task<ActionResult> GetProviceReviewer()
		{
			return await GetProviceAdminTutorReviewer();
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin|Tutor|Reviewer")]
		public async Task<ActionResult> GetProviceAdminTutorReviewer()
		{
			string message = JsonSerialize(await provinceWebService.GetProvince(base.Request));
			return ResponseJson("select", message);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public async Task<ActionResult> GetCityAdmin(int id)
		{
			return await GetCityAdminTutorReviewer(id);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Tutor")]
		public async Task<ActionResult> GetCityTutor(int id)
		{
			return await GetCityAdminTutorReviewer(id);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Reviewer")]
		public async Task<ActionResult> GetCityReviewer(int id)
		{
			return await GetCityAdminTutorReviewer(id);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin|Tutor|Reviewer")]
		public async Task<ActionResult> GetCityAdminTutorReviewer(int id)
		{
			string message = JsonSerialize(await cityWebService.GetCity(base.Request, id));
			return ResponseJson("select", message);
		}
	}
}