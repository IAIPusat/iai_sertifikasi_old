using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.Cost
{
    public class EditViewModel
    {
        public List<PacketCost> PacketCosts { get; set; }
        public List<Models.Cost> Costs { get; set; }
        public List<Models.Certification> Certifications { get; set; }
        public List<Course> Courses { get; set; }
        public List<MembershipStatu> MembershipStatus { get; set; }
        public List<Models.MembershipType> MembershipType { get; set; }
    }
}