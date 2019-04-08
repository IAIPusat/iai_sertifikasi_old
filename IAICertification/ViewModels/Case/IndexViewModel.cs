using IAICertification.Models;
using IAICertification.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.Case
{
    public class IndexViewModel
    {
        public string DisplayHistory;

        public List<Models.CaseMaking> CaseHeaders { get; set; }

        public Dictionary<string, bool> Ids { get; set; }

        public List<CaseDifficulty> CaseDifficulties { get; set; }

        public List<Models.Certification> Certifications { get; set; }

        public List<Course> Courses { get; set; }

        public List<CaseType> CaseTypes { get; set; }

        public List<CaseRole> CaseRoles { get; set; }

    }
}