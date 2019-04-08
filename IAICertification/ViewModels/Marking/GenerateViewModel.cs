using IAICertification.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.Marking
{
    public class GenerateViewModel
    {
        private CourseRepository courseRepository;
        private ExamCorrectorRepository examCorrectorRepository;

        public GenerateViewModel()
        {
            courseRepository = CourseRepository.GetInstance();
            examCorrectorRepository = ExamCorrectorRepository.GetInstance();
        }

        public List<Models.Certification> Certifications { get; set; }

        public List<Models.Period> Periods { get; set; }

        public List<Models.Course> Courses { get; set; }

        public List<DateTime> ExamDates { get; set; }

        public List<Models.ExamSchedule> ExamSchedules { get; set; }

        public List<int> NumberOfExaminee { get; set; }

        public List<DateTime> CorrectorDeadline { get; set; }

        public int CertificationId { get; set; }

        public int PeriodId { get; set; }

        public int CourseId { get; set; }

        public DateTime ExamDate { get; set; }

        public DateTime Deadline { get; set; }

        public List<DateTime> Deadlines { get; set; }

        public int GetMemberCorrector(int examScheduleId, int courseId)
        {
            Models.ExamCorrector examCorrector = examCorrectorRepository.Get(x => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == examScheduleId).LastOrDefault();

            return (int)courseRepository.Find(courseId).CourseHistories.Where(x => (x.ValidTo != null && examCorrector != null && examCorrector.GeneratedAt < x.ValidTo) || x.ValidTo == null).OrderBy(x => x.Id).FirstOrDefault().CorrectorCount;
        }
    }
}