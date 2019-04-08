using IAICertification.Models;
using IAICertification.WebServices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Web;

namespace IAICertification.Repositories
{
    public class RegionRepository : BaseRepository<Region>
    {
        private static RegionRepository instance;

        public static RegionRepository GetInstance()
        {
            return instance ?? (instance = new RegionRepository());
        }

        private RegionWebService regionWebService;

        public RegionRepository()
        {
            regionWebService = RegionWebService.GetInstance();
        }

        public List<Location> GetLocations(Expression<Func<Location, bool>> where)
        {
            return db.Locations.Where(where).ToList();
        }

        public Location RemoveLocation(Location entity)
        {
            return db.Locations.Remove(entity);
        }

        public List<Location> RemoveLocations(IEnumerable<Location> entities)
        {
            return db.Locations.RemoveRange(entities).ToList();
        }

        public Dictionary<Location, WebServiceRegion> GetDictionary(HttpRequestBase Request)
        {
            List<WebServiceRegion> regions = regionWebService.GetRegion(Request);

            return (from x in GetLocations(x => true)
                    from y in regions
                    where x.RegionId == y.Id
                    select new
                    {
                        location = x,
                        region = y
                    }).ToDictionary(t => t.location, t => t.region);
        }

        public List<WebServiceRegion> Get(HttpRequestBase Request, Dictionary<int, bool> Ids)
        {
            return Get(Request)
                    .Where(t => Ids.ContainsKey(t.Id))
                    .ToList();
        }


        public List<WebServiceRegion> Get(HttpRequestBase Request)
        {
            List<WebServiceRegion> regions = regionWebService.GetRegion(Request);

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

        public List<WebServiceRegion> GetByLocations(HttpRequestBase Request, List<Location> Locations)
        {
            return regionWebService.GetRegion(Request)
                .Where(x => Locations.Where(y => y.RegionId == x.Id).Count() > 0)
                .Distinct()
                .ToList();
        }
    }
}