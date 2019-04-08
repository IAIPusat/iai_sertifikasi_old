using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.Exercise
{
    public class IndexViewModel
    {
        public List<Models.Certification> Certifications { get; set; }

        public List<Models.CaseType> CaseTypes { get; set; }
    }
}