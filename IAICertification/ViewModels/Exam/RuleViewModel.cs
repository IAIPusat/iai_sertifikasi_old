using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.Exam
{
    public class RuleViewModel
    {
        public int examId { get; set; }

        public string rules { get; set; }
        public int ExamScheduleId { get; set; }
    }
}