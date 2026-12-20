using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.WebServices;

namespace IAICertification.ViewModels.Notification
{

	public class IndexViewModel
	{
		private UserRepository userRepository;

		private MemberWebService memberWebService;

		public List<IAICertification.Models.Notification> Notifications { get; set; }

		public HttpRequestBase Request { get; set; }

		public List<Names> Names { get; set; }

		public IndexViewModel()
		{
			userRepository = UserRepository.GetInstance();
			memberWebService = MemberWebService.GetInstance();
		}

		public string GetName(string id)
		{
			return Names.Where((Names x) => x.Id == id).FirstOrDefault().Name;
		}

		public async Task<string> GetNameIn(string id)
		{
			if (int.TryParse(id, out var userId))
			{
				IAICertification.Models.User user = userRepository.Find(userId);
				if (user != null)
				{
					return user.Username;
				}
			}
			IAICertification.Models.Member member = await memberWebService.GetMember(Request, id);
			return (member.Id == null) ? "" : member.Name;
		}

		public string GetContext(string subject)
		{
			if (subject == "Pembuatan Soal")
			{
				return "Pembuat soal";
			}
			if (subject == "Review Soal")
			{
				return "Reviewer";
			}
			if (!subject.StartsWith("Jadwal"))
			{
				switch (subject)
				{
					case "Hasil Ujian":
					case "Status Penerimaan Dokumen":
					case "Status Penerimaan Ujian":
						break;
					default:
						return "";
				}
			}
			return "Admin sertifikasi";
		}
	}
}