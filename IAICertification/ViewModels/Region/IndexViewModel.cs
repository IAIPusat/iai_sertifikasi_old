using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.Region
{
    public class IndexViewModel
    {
        public List<WebServiceRegion> Regions { get; set; }

        public Dictionary<int, bool> Ids { get; set; }
    }
}