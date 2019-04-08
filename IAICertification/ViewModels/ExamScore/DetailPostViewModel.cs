using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.ExamScore
{
    public class DetailPostViewModel
    {
        public int CertificationId { get; set; }

        public string ExamMemberId { get; set; }

        public int PeriodId { get; set; }
    }
}