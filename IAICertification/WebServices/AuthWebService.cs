using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;

namespace IAICertification.WebServices
{
    public class AuthWebService : BaseWebService
    {
        private static AuthWebService instance;

        public static AuthWebService GetInstance()
        {
            if (HttpContext.Current.Items["AuthWebService"] == null)
            {
                HttpContext.Current.Items.Add("AuthWebService", new AuthWebService());
            }

            return (AuthWebService)HttpContext.Current.Items["AuthWebService"];

            //return instance ?? (instance = new AuthWebService());
        }

        public async Task<Member> GetMemberAsync(HttpRequestBase Request)
        {
            await RequestWebServiceAsync(Request, "Auth/GetSignedInAnggota");
            return GetMember();
        }

        public Member GetMember(HttpRequestBase Request)
        {
            RequestWebService(Request, "Auth/GetSignedInAnggota");
            return GetMember();
        }

        protected Member GetMember()
        {
            Dictionary<string, object> temp = (Dictionary<string, object>)Deserialize(Response);

            Dictionary<string, object> tempChild = (Dictionary<string, object>)temp["Status"];

            if (valueHelper.IntOrDefault(tempChild["Code"]) == 200)
            {
                tempChild = (Dictionary<string, object>)temp["Auth"];

                Member member = new Member
                {
                    Id = valueHelper.StringOrDefault(tempChild["EmailIAI"]),
                    MemberId = valueHelper.StringOrDefault(tempChild["NomorAnggota"]),
                    Name = valueHelper.StringOrDefault(tempChild["NamaLengkap"]),
                    Photo = valueHelper.StringOrDefault(tempChild["FotoProfil"]),
                    MembershipType = valueHelper.StringOrDefault(tempChild["NamaJenisAnggota"]),
                    ExpiredDate = valueHelper.StringOrDefault(tempChild["TanggalBerakhir"]),
                    EmailIAI = valueHelper.StringOrDefault(tempChild["EmailIAI"])
                };

                return member;
            }
            else
            {
                return new Member();
            }
        }
    }
}