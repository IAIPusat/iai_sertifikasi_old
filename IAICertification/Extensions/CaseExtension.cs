using IAICertification.Models;
using IAICertification.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using static IAICertification.Extensions.Enums;

namespace IAICertification.Extensions
{
    public static class CaseExtension
    {
        public static string CaseStatus(this Case self)
        {
            return (self.CaseReviews.Count == 0 ? "-" :
                ((CaseStatusDesc)self.CaseReviews.OrderBy(x => x.ReviewDate).LastOrDefault().Status).ToString());
        }

        public static int CaseIndex(this Case self)
        {
            CaseMakingRepository caseMakingRepository = CaseMakingRepository.GetInstance();

            CaseMakerDetail cmd = caseMakingRepository.GetCaseMakerDetail(x => x.Id == self.CaseMakerDetailId).FirstOrDefault();
            int before = caseMakingRepository.GetCaseMakerDetail(x => x.Id < cmd.Id && x.CaseMakingId == cmd.CaseMakingId).Sum(x => x.Count);
            int index = cmd.Cases.ToList().FindIndex(x => x.Id == self.Id);

            return before + index;
        }
    }
}