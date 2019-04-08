using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.CaseMaking
{
    public class CaseReviewDetailViewModel
    {
        public CaseReviewerDetail reviewerDetail { get; set; }

        public int Skip { get; set; }
    }
}