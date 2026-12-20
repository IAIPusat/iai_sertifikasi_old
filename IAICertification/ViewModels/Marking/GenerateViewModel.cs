using System;
using System.Collections.Generic;
using System.Linq;
using IAICertification.Models;
using IAICertification.Repositories;

namespace IAICertification.ViewModels.Marking
{

	public class GenerateViewModel
	{
		private CourseRepository courseRepository;

		private ExamCorrectorRepository examCorrectorRepository;

		public List<IAICertification.Models.Certification> Certifications { get; set; }

		public List<IAICertification.Models.Period> Periods { get; set; }

		public List<Course> Courses { get; set; }

		public List<DateTime> ExamDates { get; set; }

		public List<IAICertification.Models.ExamSchedule> ExamSchedules { get; set; }

		public List<int> NumberOfExaminee { get; set; }

		public List<DateTime> CorrectorDeadline { get; set; }

		public int CertificationId { get; set; }

		public int PeriodId { get; set; }

		public int CourseId { get; set; }

		public DateTime ExamDate { get; set; }

		public DateTime Deadline { get; set; }

		public List<DateTime> Deadlines { get; set; }

		public GenerateViewModel()
		{
			courseRepository = CourseRepository.GetInstance();
			examCorrectorRepository = ExamCorrectorRepository.GetInstance();
		}

		public int GetMemberCorrector(int examScheduleId, int courseId)
		{
			ExamCorrector examCorrector = examCorrectorRepository.Get((ExamCorrector x) => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == examScheduleId).LastOrDefault();
			return (from x in courseRepository.Find(courseId).CourseHistories
					where (x.ValidTo.HasValue && examCorrector != null && examCorrector.GeneratedAt < x.ValidTo) || !x.ValidTo.HasValue
					orderby x.Id
					select x).FirstOrDefault().CorrectorCount.Value;
		}
	}
}