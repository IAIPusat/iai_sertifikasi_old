using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using IAICertification.Models;
using IAICertification.WebServices;

namespace IAICertification.ViewModels.Home
{

	public class MemberViewModel
	{
		private RegionWebService regionWebService;

		public string MemberName { get; set; }

		public ExamScheduleRegistrationDetail CloseExamSchedule { get; set; }

		public int RegisteredExamSchedule { get; set; }

		public int ScheduledExamSchedule { get; set; }

		public int PassedExamSchedule { get; set; }

		public int FailedExamSchedule { get; set; }

		public HttpRequestBase Request { get; set; }

		public List<WebServiceRegion> WebServiceRegions { get; set; }

		public MemberViewModel()
		{
			regionWebService = RegionWebService.GetInstance();
		}

		public string GetRegionName(int id)
		{
			return WebServiceRegions.Where((WebServiceRegion x) => x.Id == id).FirstOrDefault().Name;
		}

		public async Task<WebServiceRegion> GetRegionNameIn(int id)
		{
			IEnumerable<WebServiceRegion> source = (await regionWebService.GetRegion(Request)).Where((WebServiceRegion x) => x.Id == id);
			return source.FirstOrDefault();
		}
	}
}