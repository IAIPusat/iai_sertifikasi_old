using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.ExamScore
{
    public class SearchApprovalViewModel
    {
        public int CertificationId { get; set; }

        public int PeriodId { get; set; }

        public int StatusId { get; set; }
    }
}