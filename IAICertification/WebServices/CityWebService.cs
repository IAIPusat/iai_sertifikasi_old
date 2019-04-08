using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;

namespace IAICertification.WebServices
{
    public class CityWebService : BaseWebService
    {
        private static CityWebService instance;

        public static CityWebService GetInstance()
        {
            if (HttpContext.Current.Items["CityWebService"] == null)
            {
                HttpContext.Current.Items.Add("CityWebService", new CityWebService());
            }

            return (CityWebService)HttpContext.Current.Items["CityWebService"];
            //return instance ?? (instance = new CityWebService());
        }

        public async Task<List<City>> GetCity(HttpRequestBase Request, int id)
        {
            AddParameter("IDProvinsi", id.ToString());

            await RequestWebServiceAsync(Request, "KotaKabupaten/List");

            return GetCity();
        }

        protected List<City> GetCity()
        {
            Dictionary<string, object> temp = (Dictionary<string, object>)Deserialize(Response);

            Dictionary<string, object> tempChild = (Dictionary<string, object>)temp["Status"];

            if (valueHelper.IntOrDefault(tempChild["Code"]) == 200)
            {
                List<City> cities = new List<City>();
                object[] list = (object[])temp["KotaKabupaten"];

                foreach (var item in list)
                {
                    tempChild = (Dictionary<string, object>)item;

                    City city = new City()
                    {
                        Id = valueHelper.IntOrDefault(tempChild["IDKotaKabupaten"]),
                        Name = valueHelper.StringOrDefault(tempChild["NamaKotaKabupaten"])
                    };

                    cities.Add(city);
                }

                return cities;
            }
            else
            {
                return new List<City>();
            }
        }
    }
}