using IAICertification.Models;
using IAICertification.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.Exam
{
    public class ReportViewModel
    {
        private CertificationRepository certificationRepository;
        public ExamScheduleRepository examScheduleRepository;

        public ReportViewModel()
        {
            certificationRepository = CertificationRepository.GetInstance();
            examScheduleRepository = ExamScheduleRepository.GetInstance();
        }

        public RegionRepository locationRepository { get; set; }
        public ExamScheduleLocation examLocation { get; set; }
        public List<Models.Certification> certifications { get; set; }

        public int Certification { get; set; }
        public int Course { get; set; }
        public DateTime date { get; set; }
        public int ExamLocation { get; set; }
        public int Location { get; set; }

        public List<Course> GetCourses(int certificationId)
        {
            return certificationRepository.Find(certificationId).Courses.ToList();
        }

        public List<ExamScheduleLocation> GetLocations(int courseId, DateTime date)
        {
            return examScheduleRepository.GetLocations(esl => esl.ExamSchedule.CourseId == courseId &&
                esl.ExamSchedule.ExamDate == date.Date);
        }
    }
}