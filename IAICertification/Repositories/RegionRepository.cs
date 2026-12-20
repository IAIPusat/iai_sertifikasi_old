using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using System.Web;
using IAICertification.Models;
using IAICertification.WebServices;

namespace IAICertification.Repositories
{
	public class RegionRepository : BaseRepository<Region>
	{
		private static RegionRepository instance;

		private RegionWebService regionWebService;

		public static RegionRepository GetInstance()
		{
			if (HttpContext.Current.Items["RegionRepository"] == null)
			{
				HttpContext.Current.Items.Add("RegionRepository", new RegionRepository());
			}
			return (RegionRepository)HttpContext.Current.Items["RegionRepository"];
		}

		public RegionRepository()
		{
			regionWebService = RegionWebService.GetInstance();
		}

		public List<Location> GetLocations(Expression<Func<Location, bool>> where)
		{
			return Db().Locations.Where(where).ToList();
		}

		public Location RemoveLocation(Location entity)
		{
			return Db().Locations.Remove(entity);
		}

		public List<Location> RemoveLocations(IEnumerable<Location> entities)
		{
			return Db().Locations.RemoveRange(entities).ToList();
		}

		public async Task<Dictionary<Location, WebServiceRegion>> GetDictionary(HttpRequestBase Request)
		{
			List<WebServiceRegion> regions = default(List<WebServiceRegion>);
			_ = regions;
			regions = await regionWebService.GetRegion(Request);
			return (from x in GetLocations((Location x) => true)
					from y in regions
					where x.RegionId == y.Id
					select new
					{
						location = x,
						region = y
					}).ToDictionary(t => t.location, t => t.region);
		}

		public async Task<List<WebServiceRegion>> Get(HttpRequestBase Request, Dictionary<int, bool> Ids)
		{
			IEnumerable<WebServiceRegion> source = (await Get(Request)).Where((WebServiceRegion t) => Ids.ContainsKey(t.Id));
			return source.ToList();
		}

		public async Task<List<WebServiceRegion>> Get(HttpRequestBase Request)
		{
			List<WebServiceRegion> regions = await regionWebService.GetRegion(Request);
			return (from x in Get()
					join y in regions on x.Id equals y.Id
					select new WebServiceRegion
					{
						Id = y.Id,
						Name = y.Name,
						Locations = x.Locations,
						TimeDiff = x.TimeDiff
					}).ToList();
		}

		public async Task<List<WebServiceRegion>> GetByLocations(HttpRequestBase Request, List<Location> Locations)
		{
			IEnumerable<WebServiceRegion> source = (await regionWebService.GetRegion(Request)).Where((WebServiceRegion x) => Locations.Where((Location y) => y.RegionId == x.Id).Count() > 0);
			IEnumerable<WebServiceRegion> source2 = source.Distinct();
			return source2.ToList();
		}
	}
}