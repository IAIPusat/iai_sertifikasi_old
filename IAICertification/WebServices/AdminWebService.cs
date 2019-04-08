using IAICertification.Extensions;
using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;

namespace IAICertification.WebServices
{
    public class AdminWebService : BaseWebService
    {
        private static AdminWebService instance;

        public static AdminWebService GetInstance()
        {
            if (HttpContext.Current.Items["AdminWebService"] == null)
            {
                HttpContext.Current.Items.Add("AdminWebService", new AdminWebService());
            }

            return (AdminWebService)HttpContext.Current.Items["AdminWebService"];
            //return instance ?? (instance = new AdminWebService());
        }

        public async Task<Admin> GetAdmin(HttpRequestBase Request, string email, string password)
        {
            AddParameter("EmailAdmin", email);
            AddParameter("Password", password.ToSHA1().ToUpper());

            await RequestWebServiceAsync(Request, "Admin/Auth");

            return GetAdmin();
        }

        protected Admin GetAdmin()
        {
            Dictionary<string, object> temp = (Dictionary<string, object>)Deserialize(Response);

            Dictionary<string, object> tempChild = (Dictionary<string, object>)temp["Status"];

            if (valueHelper.IntOrDefault(tempChild["Code"]) == 200)
            {
                tempChild = (Dictionary<string, object>)temp["Admin"];

                Admin admin = new Admin
                {
                    Username = valueHelper.StringOrDefault(tempChild["NamaAdmin"]),
                    Email = valueHelper.StringOrDefault(tempChild["EmailAdmin"]),
                    Status = valueHelper.StringOrDefault(tempChild["Status"])
                };

                if (tempChild["Aplikasi"] != null)
                {
                    tempChild = (Dictionary<string, object>)tempChild["Aplikasi"];
                    admin.Application = new Application
                    {
                        Id = valueHelper.IntOrDefault(tempChild["IDAplikasi"]),
                        Name = valueHelper.StringOrDefault(tempChild["NamaAplikasi"])
                    };
                }

                return admin;
            }
            else
            {
                return new Admin();
            }
        }
    }
}