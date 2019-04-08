using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.CaseMaking
{
    public class CreateViewModel
    {
        public List<CaseRole> CaseRoles { get; set; }

        public List<CaseType> CaseTypes { get; set; }

        public List<Models.Certification> Certifications { get; set; }

        public List<Models.User> Tutors { get; set; }

        public List<Models.User> Reviewers { get; set; }
    }
}