using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using static IAICertification.Extensions.Enums;

namespace IAICertification.Extensions
{
    public static class CaseReviewExtension
    {
        public static CaseStatusDesc CaseStatus(this CaseReview self)
        {
            return (CaseStatusDesc)self.Status;
        }
    }
}