using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.ExamReport
{
    public class TrackingPostViewModel
    {
        public int CertificationId { get; set; }

        public int CourseId { get; set; }

        public int PeriodId { get; set; }

        public DateTime? StartDate { get; set; }

        public DateTime? EndDate { get; set; }
    }
}