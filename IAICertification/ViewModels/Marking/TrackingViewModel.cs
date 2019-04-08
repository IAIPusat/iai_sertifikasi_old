using IAICertification.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.Marking
{
    public class TrackingViewModel
    {
        private CourseRepository courseRepository;
        private ExamCorrectorRepository examCorrectorRepository;

        public TrackingViewModel()
        {
            courseRepository = CourseRepository.GetInstance();
            examCorrectorRepository = ExamCorrectorRepository.GetInstance();
        }

        public List<Models.Certification> Certifications { get; set; }

        public Dictionary<int, string> Statuses { get; set; }

        public List<Models.ExamSchedule> ExamSchedules { get; set; }

        public int GetMemberCorrector(int examScheduleId, int courseId)
        {
            Models.ExamCorrector examCorrector = examCorrectorRepository.Get(x => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == examScheduleId).LastOrDefault();

            return (int)courseRepository.Find(courseId).CourseHistories.Where(x => (x.ValidTo != null && examCorrector != null && examCorrector.GeneratedAt < x.ValidTo) || x.ValidTo == null).OrderBy(x => x.Id).FirstOrDefault().CorrectorCount;
        }
    }
}