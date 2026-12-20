using System.Collections.Generic;
using System.Linq;
using IAICertification.Models;
using IAICertification.Repositories;

namespace IAICertification.ViewModels.ExamReport
{

	public class IndexViewModel
	{
		private ExamScheduleRepository examScheduleRepository;

		public List<ExamScheduleLocationInvigilator> Invigilators { get; set; }

		public List<ExamReportFilterOption> Certifications { get; set; }

		public List<ExamReportFilterOption> Courses { get; set; }

		public List<ExamReportFilterOption> Locations { get; set; }

		public IndexViewModel()
		{
			examScheduleRepository = new ExamScheduleRepository();
		}

		public ExamScheduleLocation GetExamScheduleLocation(int id)
		{
			return examScheduleRepository.GetLocations((ExamScheduleLocation x) => x.Id == id).FirstOrDefault();
		}
	}

	public class ExamReportFilterOption
	{
		public int Id { get; set; }

		public string Name { get; set; }
	}
}