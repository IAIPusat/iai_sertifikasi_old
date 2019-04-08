using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.Cost
{
    public class CreateViewModel
    {
        public Models.Certification Certification { get; set; }

        public Models.PacketCost PacketCost { get; set; }

        public List<Models.Certification> Certifications { get; set; }

        public List<Models.Cost> Costs { get; set; }

        public List<Models.Course> Courses { get; set; }

        public List<Models.MembershipStatu> MembershipStatus { get; set; }

        public List<Models.MembershipType> MembershipType { get; set; }
    }
}