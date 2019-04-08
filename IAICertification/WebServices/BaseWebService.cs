using IAICertification.Helpers;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Web;

namespace IAICertification.WebServices
{
    public class BaseWebService
    {
        protected string BaseUrl;
        protected string AppKey;
        protected Dictionary<string, string> Parameters;
        protected string Response;

        protected JSONHelper jsonHelper;
        protected ValueHelper valueHelper;

        public BaseWebService()
        {
            BaseUrl = ConfigurationManager.AppSettings["API"];
            AppKey = "mere7d3EPSWxCQQWHEjU";

            jsonHelper = JSONHelper.GetInstance();
            valueHelper = ValueHelper.GetInstance();
        }

        protected void RequestWebService(HttpRequestBase Request, String Url)
        {
            WebClient client = new WebClient();
            client.Headers[HttpRequestHeader.ContentType] = "application/x-www-form-urlencoded";
            client.Headers[HttpRequestHeader.Accept] = "application/json";
            client.Headers[HttpRequestHeader.Cookie] = Request.Headers[HttpRequestHeader.Cookie.ToString()];

            var param = new System.Collections.Specialized.NameValueCollection();
            foreach (var item in GetParameters())
            {
                param.Add(item.Key, item.Value);
            }

            byte[] responseBytes = client.UploadValues(BaseUrl + Url, "POST", param);
            Response = Encoding.UTF8.GetString(responseBytes);

            DestroyParameters();
        }

        protected async Task RequestWebServiceAsync(HttpRequestBase Request, String Url)
        {
            WebClient client = new WebClient();
            client.Headers[HttpRequestHeader.ContentType] = "application/x-www-form-urlencoded";
            client.Headers[HttpRequestHeader.Accept] = "application/json";
            client.Headers[HttpRequestHeader.Cookie] = Request.Headers[HttpRequestHeader.Cookie.ToString()];

            var param = new System.Collections.Specialized.NameValueCollection();
            foreach (var item in GetParameters())
            {
                param.Add(item.Key, item.Value);
            }

            byte[] responseBytes = await client.UploadValuesTaskAsync(BaseUrl + Url, "POST", param);
            Response = Encoding.UTF8.GetString(responseBytes);

            DestroyParameters();
        }

        protected Dictionary<string, string> CreateParameters()
        {
            Parameters = new Dictionary<string, string>();
            Parameters.Add("Key", AppKey);
            Parameters.Add("IDRequest", Guid.NewGuid().ToString());

            return Parameters;
        }

        protected Dictionary<string, string> GetParameters()
        {
            if (Parameters == null)
            {
                return CreateParameters();
            }
            return Parameters;
        }

        protected void AddParameter(string Key, string Value)
        {
            Parameters = GetParameters();

            if (Parameters.ContainsKey(Key))
                Parameters[Key] = Value;
            else
                Parameters.Add(Key, Value);
        }

        protected void DestroyParameters()
        {
            Parameters = null;
        }

        protected object Deserialize(string json)
        {
            jsonHelper = JSONHelper.GetInstance();
            return jsonHelper.Deserialize(json);
        }
    }
}