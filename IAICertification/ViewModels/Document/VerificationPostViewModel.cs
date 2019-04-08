using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.Document
{
    public class VerificationPostViewModel
    {
        public Dictionary<int, bool> Ids { get; set; }

        public int Status { get; set; }

        public string Description { get; set; }
    }
}