using IAICertification.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.ExamReport
{
    public class TrackingViewModel
    {
        private ExamReportRepository examReportRepository;

        public TrackingViewModel()
        {
            examReportRepository = ExamReportRepository.GetInstance();
        }

        public List<Models.Certification> Certifications { get; set; }

        public List<Models.ExamSchedule> ExamSchedules { get; set; }

        public string GetReport(int userId, int locationId)
        {
            Models.ExamReport examReport = examReportRepository.Get(x => x.UserId == userId && x.ExamScheduleLocationId == locationId).FirstOrDefault();

            return examReport == null ? "" : examReport.Description;
        }
    }
}