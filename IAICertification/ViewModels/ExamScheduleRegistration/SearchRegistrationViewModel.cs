using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.ExamScheduleRegistration
{
    public class SearchRegistrationViewModel
    {
        public int CertificationId { get; set; }

        public int PeriodId { get; set; }

        public int CourseId { get; set; }

        public int StatusId { get; set; }
    }
}