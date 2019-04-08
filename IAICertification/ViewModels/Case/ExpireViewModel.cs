using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.Case
{
    public class ExpireViewModel
    {
        public List<Models.CaseMaking> CaseHeaders { get; set; }

        public List<List<Models.Case>> Cases { get; set; }
    }
}