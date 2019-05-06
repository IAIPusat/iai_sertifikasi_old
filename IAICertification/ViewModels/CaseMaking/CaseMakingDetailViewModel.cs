using IAICertification.Models;
using IAICertification.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using static IAICertification.Extensions.Enums;

namespace IAICertification.ViewModels.CaseMaking
{
    public class CaseMakingDetailViewModel
    {
        private CaseRepository caseRepository;

        public CaseMakingDetailViewModel()
        {
            caseRepository = CaseRepository.GetInstance();
        }

        public CaseRole CaseRole { get; set; }

        public CaseType CaseType { get; set; }

        public Course Course { get; set; }

        public CaseMakerDetail CaseMakerDetail { get; set; }

        public List<Models.Case> Cases { get; set; }

        public string GetStatus(int id)
        {
            if (caseRepository.Find(id).CaseReviews.Count() <= 0)
            {
                return "-";
            }
            else
            {
                int status = caseRepository.Find(id).CaseReviews.OrderBy(x => x.ReviewDate).LastOrDefault().Status;

                switch (status)
                {
                    case -1:
                        return CaseStatusDesc.Ditolak.ToString();
                    case 1:
                        return CaseStatusDesc.Diterima.ToString();
                    case 0:
                        return CaseStatusDesc.Revisi.ToString();
                }

                return "-";
            }
        }

        public DateTime? GetEndRevisionDate(Models.Case c)
        {
            if (c.CaseReviews.Count() <= 0)
                return null;

            DateTime end = c.CaseReviews.OrderByDescending(x => x.ReviewDate).FirstOrDefault().ReviewDate.AddDays(14);

            if (c.CaseMakerDetail.EndDate < end)
                return c.CaseMakerDetail.EndDate;
            return end;
        }
    }
}