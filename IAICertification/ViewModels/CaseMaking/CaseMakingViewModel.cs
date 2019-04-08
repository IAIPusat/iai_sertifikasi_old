using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.CaseMaking
{
    public class CaseMakingViewModel
    {
        public List<CaseMakerDetail> CaseMakerDetails { get; set; }

        public string GetStatus(List<Models.Case> a, int b)
        {
            return a.Where(x => x.CaseReviews.Count() > 0 && x.CaseReviews.OrderByDescending(y => y.ReviewDate).FirstOrDefault().Status == 1).Count() < b ? "Belum Selesai" : "Selesai";
        }
    }
}