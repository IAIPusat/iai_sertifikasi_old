using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.MembershipStatus
{
    public class IndexViewModel
    {
        public List<Models.MembershipStatu> MembershipStatuses { get; set; }

        public Dictionary<int, bool> Ids { get; set; }
    }
}