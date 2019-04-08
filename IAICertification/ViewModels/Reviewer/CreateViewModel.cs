using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.Reviewer
{
    public class CreateViewModel
    {
        public List<CaseRole> CaseRoles { get; set; }

        public List<CaseType> CaseTypes { get; set; }

        public List<Models.Certification> Certifications { get; set; }

        public List<Province> Provinces { get; set; }
    }
}