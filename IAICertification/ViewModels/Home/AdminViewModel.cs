using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.Home
{
    public class AdminViewModel
    {
        public int CaseMakingCount { get; set; }

        public int CaseReviewCount { get; set; }

        public int ExamMarkingCount { get; set; }

        public int ExamProctorCount { get; set; }
    }
}