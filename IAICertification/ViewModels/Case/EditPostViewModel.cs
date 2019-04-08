using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.Case
{
    public class EditPostViewModel
    {
        public Models.Case Case { get; set; }

        public string CaseAnswer { get; set; }

        public string Notes { get; set; }
    }
}