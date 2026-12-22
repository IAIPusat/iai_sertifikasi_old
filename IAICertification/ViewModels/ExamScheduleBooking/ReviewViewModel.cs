using System;

namespace IAICertification.ViewModels.ExamScheduleBooking
{
    public class ReviewViewModel
    {
        public int LocationId { get; set; }
        public int MembershipTypeId { get; set; }
        public int CertificationId { get; set; }
        public string Certification { get; set; }
        public string Course { get; set; }
        public string Location { get; set; }
        public string MembershipType { get; set; }
        public DateTime ExamDate { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public string Agreement { get; set; }
    }
}
