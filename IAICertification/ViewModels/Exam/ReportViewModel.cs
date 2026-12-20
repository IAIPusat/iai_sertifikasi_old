using System;
using System.Collections.Generic;
using System.Linq;
using IAICertification.Models;
using IAICertification.Repositories;

namespace IAICertification.ViewModels.Exam
{

	public class ReportViewModel
	{
		private CertificationRepository certificationRepository;

		public ExamScheduleRepository examScheduleRepository;

		public RegionRepository locationRepository { get; set; }

		public ExamScheduleLocation examLocation { get; set; }

		public List<IAICertification.Models.Certification> certifications { get; set; }

		public int Certification { get; set; }

		public int Course { get; set; }

		public DateTime date { get; set; }

		public int ExamLocation { get; set; }

		public int Location { get; set; }

		public ReportViewModel()
		{
			certificationRepository = CertificationRepository.GetInstance();
			examScheduleRepository = ExamScheduleRepository.GetInstance();
		}

		public List<Course> GetCourses(int certificationId)
		{
			return certificationRepository.Find(certificationId).Courses.ToList();
		}

		public List<ExamScheduleLocation> GetLocations(int courseId, DateTime date)
		{
			return examScheduleRepository.GetLocations((ExamScheduleLocation esl) => esl.ExamSchedule.CourseId == courseId && esl.ExamSchedule.ExamDate == ((DateTime)date).Date);
		}
	}
}