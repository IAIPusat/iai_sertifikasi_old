using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.MembershipType
{
    public class IndexViewModel
    {
        public List<Models.MembershipType> MembershipTypes { get; set; }

        public Dictionary<int, bool> Ids { get; set; }
    }
}