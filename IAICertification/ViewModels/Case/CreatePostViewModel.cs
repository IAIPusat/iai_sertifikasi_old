using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.Case
{
    public class CreatePostViewModel
    {
        public int CertificationId { get; set; }

        public int CourseId { get; set; }

        public int CaseTypeId { get; set; }

        public int CaseRoleId { get; set; }

        public Models.Case Case { get; set; }

        public string CaseAnswer { get; set; }
    }
}