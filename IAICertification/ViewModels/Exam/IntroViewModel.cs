using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.Exam
{
    public class IntroViewModel
    {
        public ExamScheduleRegistrationDetail registrationDetail { get; set; }

        public Models.MembershipType memberType { get; set; }

        public Dictionary<string, int> cases { get; set; }
    }
}