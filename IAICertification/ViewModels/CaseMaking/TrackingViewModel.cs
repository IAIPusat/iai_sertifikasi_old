using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using static IAICertification.Extensions.Enums;

namespace IAICertification.ViewModels.CaseMaking
{
    public class TrackingViewModel
    {
        public List<Models.Certification> Certifications { get; set; }

        public List<Course> Courses { get; set; }

        public List<CaseType> CaseTypes { get; set; }

        public List<CaseRole> CaseRoles { get; set; }

        public Dictionary<int, string> Statuses { get; set; }

        public List<CaseMakerDetail> CaseMakerDetails { get; set; }

        public List<CaseReviewerDetail> CaseReviewerDetails { get; set; }

        public string GetStatus(List<Models.Case> cases, int count_2)
        {
            int count_1 = cases.Where(x => x.CaseReviews.Count() > 0 &&
                            x.CaseReviews.OrderByDescending(y => y.ReviewDate).FirstOrDefault().Status == 1).Count();

            if (count_1 < count_2)
            {
                return TrackingStatus.Belum_Selesai.ToString().Replace("_", " ");
            }
            return TrackingStatus.Selesai.ToString();
        }

        public double GetHonor(Models.User user, Models.CaseMaking caseMaking, List<Models.Case> cases)
        {
            int count = cases.Where(x => x.CaseReviews.Count() > 0 &&
                            x.CaseReviews.OrderByDescending(y => y.ReviewDate).FirstOrDefault().Status == 1).Count();

            UserTypeDetail temp = user.UserTypeDetails.Where(x => x.UserType.Name.ToLower() == "pembuat soal"
                        && x.CaseRoleId == caseMaking.CaseRoleId
                        && x.CaseTypeId == caseMaking.CaseTypeId
                        && x.CertificationId == caseMaking.Course.CertificationId)
                .FirstOrDefault();

            return (double)(temp == null ? 0 : temp.Cost * count);

            //return (double)(user.UserTypeDetails.Where(x => x.UserType.Name.ToLower() == "pembuat soal"
            //            && x.CaseRoleId == caseMaking.CaseRoleId
            //            && x.CaseTypeId == caseMaking.CaseTypeId
            //            && x.CertificationId == caseMaking.Course.CertificationId)
            //    .FirstOrDefault().Cost * count);
        }

        public double GetHonorReviewer(Models.User user, Models.CaseMaking caseMaking, CaseReviewerDetail crd)
        {
            int count = crd.CaseReviews.Select(x => x.Case).Distinct().Where(x => x.CaseReviews.Count() > 0 &&
                                x.CaseReviews.OrderByDescending(y => y.ReviewDate).FirstOrDefault().Status == 1).Count();

            UserTypeDetail temp = user.UserTypeDetails.Where(x => x.UserType.Name.ToLower() == "reviewer"
                        && x.CaseRoleId == caseMaking.CaseRoleId
                        && x.CaseTypeId == caseMaking.CaseTypeId
                        && x.CertificationId == caseMaking.Course.CertificationId)
                .FirstOrDefault();

            return (double)(temp == null ? 0 : temp.Cost * count);

            //return (double)(user.UserTypeDetails.Where(x => x.UserType.Name.ToLower() == "reviewer"
            //            && x.CaseRoleId == caseMaking.CaseRoleId
            //            && x.CaseTypeId == caseMaking.CaseTypeId
            //            && x.CertificationId == caseMaking.Course.CertificationId)
            //    .FirstOrDefault().Cost * count);
        }
    }
}