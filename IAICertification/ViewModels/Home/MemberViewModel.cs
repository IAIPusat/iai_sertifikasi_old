using IAICertification.Models;
using IAICertification.WebServices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;

namespace IAICertification.ViewModels.Home
{
    public class MemberViewModel
    {
        private RegionWebService regionWebService;

        public MemberViewModel()
        {
            regionWebService = RegionWebService.GetInstance();
        }

        public string MemberName { get; set; }

        public Models.ExamScheduleRegistrationDetail CloseExamSchedule { get; set; }

        public int RegisteredExamSchedule { get; set; }

        public int ScheduledExamSchedule { get; set; }

        public int PassedExamSchedule { get; set; }

        public int FailedExamSchedule { get; set; }

        public HttpRequestBase Request { get; set; }

        public List<WebServiceRegion> WebServiceRegions { get; set; }

        public string GetRegionName(int id)
        {
            return WebServiceRegions.Where(x => x.Id == id).FirstOrDefault().Name;
        }

        public async Task<WebServiceRegion> GetRegionNameIn(int id)
        {
            WebServiceRegion region = (await regionWebService.GetRegion(Request)).Where(x => x.Id == id).FirstOrDefault();
            return region;
        }
    }
}