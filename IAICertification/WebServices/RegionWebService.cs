using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;

namespace IAICertification.WebServices
{
    public class RegionWebService : BaseWebService
    {
        private static RegionWebService instance;

        public static RegionWebService GetInstance()
        {
            if (HttpContext.Current.Items["RegionWebService"] == null)
            {
                HttpContext.Current.Items.Add("RegionWebService", new RegionWebService());
            }

            return (RegionWebService)HttpContext.Current.Items["RegionWebService"];
            //return instance ?? (instance = new RegionWebService());
        }

        public async Task<List<WebServiceRegion>> GetRegion(HttpRequestBase Request)
        {
            await RequestWebServiceAsync(Request, "Wilayah/List");
            return GetRegion();
        }

        protected List<WebServiceRegion> GetRegion()
        {
            Dictionary<string, object> temp = (Dictionary<string, object>)Deserialize(Response);

            Dictionary<string, object> tempChild = (Dictionary<string, object>)temp["Status"];

            if (valueHelper.IntOrDefault(tempChild["Code"]) == 200)
            {
                List<WebServiceRegion> regions = new List<WebServiceRegion>();
                object[] list = (object[])temp["Wilayah"];

                foreach (var item in list)
                {
                    tempChild = (Dictionary<string, object>)item;

                    WebServiceRegion region = new WebServiceRegion()
                    {
                        Id = valueHelper.IntOrDefault(tempChild["IDWilayah"]),
                        Name = valueHelper.StringOrDefault(tempChild["NamaWilayah"])
                    };

                    regions.Add(region);
                }

                return regions;
            }
            else
            {
                return new List<WebServiceRegion>();
            }
        }
    }
}