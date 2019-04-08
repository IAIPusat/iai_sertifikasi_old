using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.Case
{
    public class ReviewViewModel
    {
        public CaseReviewerDetail reviewerDetail { get; set; }

        public Models.Case caseToReview { get; set; }

        public bool editable { get; set; }

        public string Notes { get; set; }
    }
}