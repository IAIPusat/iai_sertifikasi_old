using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.ExamScore
{
    public class YudisiumPostViewModel
    {
        public Dictionary<int, bool> Ids { get; set; }

        public int Status { get; set; }
    }
}