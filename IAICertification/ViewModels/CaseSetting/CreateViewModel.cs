using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.CaseSetting
{
    public class CreateViewModel
    {
        public List<Models.CaseSetting> CaseSettings { get; set; }

        public List<Models.Certification> Certifications { get; set; }

        public List<CaseType> CaseTypes { get; set; }

        public List<CaseDifficulty> CaseDifficulties { get; set; }
    }
}