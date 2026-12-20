using System;
using System.Collections.Generic;
using System.Linq;
using IAICertification.Models;
using IAICertification.Repositories;

namespace IAICertification.ViewModels.ExamReport
{

	public class CreateViewModel
	{
		private CourseRepository courseRepository;

		public ExamScheduleRepository examScheduleRepository;

		public ExamScheduleLocation examLocation { get; set; }

		public List<ExamScheduleLocationInvigilator> Invigilators { get; set; }

		public List<IAICertification.Models.Certification> certifications { get; set; }

		public int Certification { get; set; }

		public int Course { get; set; }

		public DateTime date { get; set; }

		public int ExamScheduleLocationId { get; set; }

		public CreateViewModel()
		{
			courseRepository = CourseRepository.GetInstance();
			examScheduleRepository = ExamScheduleRepository.GetInstance();
		}

		public List<Course> GetCourses(int certificationId)
		{
			return courseRepository.Get((Course x) => x.CertificationId == certificationId).ToList();
		}

		public List<ExamScheduleLocation> GetLocations(int courseId, DateTime date)
		{
			DateTime temp = date.Date;
			return examScheduleRepository.GetLocations((ExamScheduleLocation esl) => esl.ExamSchedule.CourseId == courseId && esl.ExamSchedule.ExamDate == temp).ToList();
		}
	}
}