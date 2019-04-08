using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.Reviewer
{
    public class IndexViewModel
    {
        public List<Models.User> Users { get; set; }

        public Dictionary<int, bool> Ids { get; set; }
    }
}