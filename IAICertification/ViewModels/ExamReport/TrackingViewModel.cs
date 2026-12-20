using System.Collections.Generic;
using System.Linq;
using IAICertification.Models;
using IAICertification.Repositories;

namespace IAICertification.ViewModels.ExamReport
{

	public class TrackingViewModel
	{
		private ExamReportRepository examReportRepository;

		public List<IAICertification.Models.Certification> Certifications { get; set; }

		public List<IAICertification.Models.ExamSchedule> ExamSchedules { get; set; }

		public TrackingViewModel()
		{
			examReportRepository = ExamReportRepository.GetInstance();
		}

		public string GetReport(int userId, int locationId)
		{
			IAICertification.Models.ExamReport examReport = examReportRepository.Get((IAICertification.Models.ExamReport x) => x.UserId == userId && x.ExamScheduleLocationId == locationId).FirstOrDefault();
			if (examReport != null)
			{
				return examReport.Description;
			}
			return "";
		}
	}
}