using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.Marking
{
    public class IndexViewModel
    {

        public List<CorrectionHistory> Histories { get; set; }

        public List<ExamScoresHistory> Exams { get; set; }

        public List<Models.Certification> Certifications { get; set; }

        public List<Models.Period> Periods { get; set; }

        public List<Models.Course> Courses { get; set; }

        public List<DateTime> ExamDates { get; set; }

        public List<String> StartTimes { get; set; }

        public int CertificationId { get; set; }

        public int CourseId { get; set; }

        public int PeriodId { get; set; }

        public DateTime ExamDate { get; set; }

        public TimeSpan StartTime { get; set; }
    }

    public class ExamScoresHistory
    {
        public Models.Member Member { get; set; }

        public string RegistrationDetailId { get; set; }

        public string ExamMemberId { get; set; }

        public int MultipleChoiceScore { get; set; }

        public int EssayScore { get; set; }

        public int CasesScore { get; set; }

        public int MultipleChoiceCount { get; set; }

        public int EssayCount { get; set; }

        public int CasesCount { get; set; }
    }

    public class CorrectionHistory
    {
        public Models.ExamSchedule ExamSchedule { get; set; }

        public int ExamRegistrationDetailId { get; set; }

        public DateTime Deadline { get; set; }

        public int NumberOfExaminee { get; set; }

        public int NumberOfCorrectionDone { get; set; }

        public string Status { get; set; }
    }
}