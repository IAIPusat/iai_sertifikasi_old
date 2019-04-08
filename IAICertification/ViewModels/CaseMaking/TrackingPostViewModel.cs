using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.CaseMaking
{
    public class TrackingPostViewModel
    {
        public int CertificationId { get; set; }

        public int CourseId { get; set; }

        public int StatusId { get; set; }

        public int CaseTypeId { get; set; }

        public int CaseRoleId { get; set; }

        public DateTime? StartDate { get; set; }

        public DateTime? EndDate { get; set; }
    }
}