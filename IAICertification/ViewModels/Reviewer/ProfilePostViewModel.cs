using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.Reviewer
{
    public class ProfilePostViewModel
    {
        public List<int> Certifications { get; set; }

        public List<int> CaseRoles { get; set; }

        public List<int> CaseTypes { get; set; }

        public Models.User User { get; set; }
    }
}