using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.ExamScheduleRegistration
{
    public class SearchExamScheduleViewModel
    {
        public int CertificationId { get; set; }

        public int MembershipTypeId { get; set; }

        public int PeriodId { get; set; }

        public int RegionId { get; set; }

        public int LocationId { get; set; }
    }
}