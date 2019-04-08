using IAICertification.Models;
using IAICertification.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.ExamReport
{
    public class CreateViewModel
    {
        private CourseRepository courseRepository;
        public ExamScheduleRepository examScheduleRepository;

        public CreateViewModel()
        {
            courseRepository = CourseRepository.GetInstance();
            examScheduleRepository = ExamScheduleRepository.GetInstance();
        }

        public ExamScheduleLocation examLocation { get; set; }

        public List<Models.Certification> certifications { get; set; }

        public int CertificationId { get; set; }
        public int CourseId { get; set; }
        public DateTime date { get; set; }
        public int ExamLocation { get; set; }

        public List<Course> GetCourses(int certificationId)
        {
            return courseRepository
                .Get(x => x.CertificationId == certificationId)
                .ToList();
        }

        public List<ExamScheduleLocation> GetLocations(int courseId, DateTime date)
        {
            if (date == null) date = DateTime.Now;

            DateTime temp = date.Date;

            return examScheduleRepository.GetLocations(esl => esl.ExamSchedule.CourseId == courseId &&
                esl.ExamSchedule.ExamDate == temp).ToList();
        }
    }
}