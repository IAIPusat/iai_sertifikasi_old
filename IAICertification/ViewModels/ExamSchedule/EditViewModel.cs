using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.ExamSchedule
{
    public class EditViewModel : CreateViewModel
    {
        public int Certification { get; set; }

        public int Period { get; set; }

        public int Course { get; set; }

        public List<Models.ExamSchedule> ExamSchedules { get; set; }
    }
}