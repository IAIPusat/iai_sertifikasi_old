using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using IAICertification.Models;
using IAICertification.WebServices;

namespace IAICertification.ViewModels.Document
{

	public class VerificationViewModel
	{
		private MemberWebService memberWebService;

		public List<IAICertification.Models.Member> Members { get; set; }

		public HttpRequestBase Request { get; set; }

		public List<IAICertification.Models.Certification> Certifications { get; set; }

		public Dictionary<int, string> Statuses { get; set; }

		public List<IAICertification.Models.Document> Documents { get; set; }

		public int TotalCount { get; set; }

		public int CurrentPage { get; set; }

		public VerificationViewModel()
		{
			memberWebService = MemberWebService.GetInstance();
		}

		public IAICertification.Models.Member GetMember(string email)
		{
			return Members.Where((IAICertification.Models.Member x) => x.EmailIAI == email).FirstOrDefault();
		}

		public async Task<IAICertification.Models.Member> GetMemberIn(string email)
		{
			return await memberWebService.GetMember(Request, email);
		}
	}
}