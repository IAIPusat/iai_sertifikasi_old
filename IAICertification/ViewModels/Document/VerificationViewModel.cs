using IAICertification.WebServices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;

namespace IAICertification.ViewModels.Document
{
    public class VerificationViewModel
    {
        private MemberWebService memberWebService;

        public VerificationViewModel()
        {
            memberWebService = MemberWebService.GetInstance();
        }

        public List<Models.Member> Members { get; set; }

        public Models.Member GetMember(string email)
        {
            return Members.Where(x => x.EmailIAI == email).FirstOrDefault();
        }

        public async Task<Models.Member> GetMemberIn(string email)
        {
            return await memberWebService.GetMember(this.Request, email);
        }

        public HttpRequestBase Request { get; set; }

        public List<Models.Certification> Certifications { get; set; }

        public Dictionary<int, string> Statuses { get; set; }

        public List<Models.Document> Documents { get; set; }
    }
}