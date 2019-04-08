using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.Exam
{
    public class ExamPostViewModel
    {
        public ExamScheduleRegistrationDetail registrationDetail { get; set; }
        //public ExamCaseHeader caseHeader { get; set; }
        public Dictionary<int, string> answers { get; set; }
    }
}