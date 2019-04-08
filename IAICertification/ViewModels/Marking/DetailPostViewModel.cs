using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.Marking
{
    public class DetailPostViewModel
    {
        public Dictionary<string, bool> Ids { get; set; }

        public int CorrectorId { get; set; }

        public int ExamScheduleRegistrationDetailId { get; set; }

        public DateTime Deadline { get; set; }
    }
}