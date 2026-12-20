using System.Collections.Generic;
using System.Threading.Tasks;
using System.Web;
using IAICertification.Models;

namespace IAICertification.WebServices
{

	public class ProvinceWebService : BaseWebService
	{
		private static ProvinceWebService instance;

		public static ProvinceWebService GetInstance()
		{
			if (HttpContext.Current.Items["ProvinceWebService"] == null)
			{
				HttpContext.Current.Items.Add("ProvinceWebService", new ProvinceWebService());
			}
			return (ProvinceWebService)HttpContext.Current.Items["ProvinceWebService"];
		}

		public async Task<List<Province>> GetProvince(HttpRequestBase Request)
		{
			await RequestWebServiceAsync(Request, "Provinsi/List");
			return GetProvince();
		}

		protected List<Province> GetProvince()
		{
			Dictionary<string, object> temp = (Dictionary<string, object>)Deserialize(Response);
			Dictionary<string, object> tempChild = (Dictionary<string, object>)temp["Status"];
			if (valueHelper.IntOrDefault(tempChild["Code"]) == 200)
			{
				List<Province> provinces = new List<Province>();
				object[] list = (object[])temp["Provinsi"];
				object[] array = list;
				foreach (object item in array)
				{
					tempChild = (Dictionary<string, object>)item;
					Province province = new Province
					{
						Id = valueHelper.IntOrDefault(tempChild["IDProvinsi"]),
						Name = valueHelper.StringOrDefault(tempChild["NamaProvinsi"])
					};
					provinces.Add(province);
				}
				return provinces;
			}
			return new List<Province>();
		}
	}
}