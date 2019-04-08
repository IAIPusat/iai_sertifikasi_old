using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.Marking
{
    public class SearchMarkingViewModel
    {
        public int Certification { get; set; }

        public int Course { get; set; }

        public int Period { get; set; }

        public string ExamDate { get; set; }
    }
}