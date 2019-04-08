using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.Tutor
{
    public class EditViewModel
    {
        public List<UserType> UserTypes { get; set; }

        public Models.User User { get; set; }

        public List<Province> Provinces { get; set; }

        public List<City> Cities { get; set; }

        public List<CaseRole> CaseRoles { get; set; }

        public List<CaseType> CaseTypes { get; set; }

        public List<Models.Certification> Certifications { get; set; }
    }
}