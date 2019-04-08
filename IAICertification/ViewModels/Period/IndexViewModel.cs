using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.Period
{
    public class IndexViewModel
    {
        public List<Models.Period> Periods { get; set; }

        public List<Models.Certification> Certifications { get; set; }

        public Dictionary<int, bool> Ids { get; set; }
    }
}