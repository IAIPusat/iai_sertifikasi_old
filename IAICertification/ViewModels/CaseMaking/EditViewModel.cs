using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.CaseMaking
{
    public class EditViewModel
    {
        public List<Models.CaseMaking> CaseMakings { get; set; }

        public List<Models.CaseRole> CaseRoles { get; set; }

        public List<Models.CaseType> CaseTypes { get; set; }

        public List<Models.Certification> Certifications { get; set; }

        public List<Models.User> Tutors { get; set; }

        public List<Models.User> Reviewers { get; set; }
    }
}