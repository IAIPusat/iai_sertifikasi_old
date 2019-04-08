using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.Case
{
    public class EditViewModel
    {
        public List<CaseMakerDetail> CaseMakerDetails { get; set; }

        public List<CaseDifficulty> CaseDifficulties { get; set; }

        public List<Models.Case> Cases { get; set; }

        public int CaseId { get; set; }
    }
}