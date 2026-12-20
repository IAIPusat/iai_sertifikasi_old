using System.Collections.Generic;
using System.Linq;
using IAICertification.Extensions;
using IAICertification.Models;

namespace IAICertification.ViewModels.CaseMaking
{

	public class TrackingViewModel
	{
		public List<IAICertification.Models.Certification> Certifications { get; set; }

		public List<Course> Courses { get; set; }

		public List<CaseType> CaseTypes { get; set; }

		public List<CaseRole> CaseRoles { get; set; }

		public Dictionary<int, string> Statuses { get; set; }

		public List<CaseMakerDetail> CaseMakerDetails { get; set; }

		public List<CaseReviewerDetail> CaseReviewerDetails { get; set; }

		public string GetStatus(List<IAICertification.Models.Case> cases, int count_2)
		{
			int count_3 = cases.Where((IAICertification.Models.Case x) => x.CaseReviews.Count() > 0 && x.CaseReviews.OrderByDescending((CaseReview y) => y.ReviewDate).FirstOrDefault().Status == 1).Count();
			if (count_3 < count_2)
			{
				return Enums.TrackingStatus.Belum_Selesai.ToString().Replace("_", " ");
			}
			return Enums.TrackingStatus.Selesai.ToString();
		}

		public double GetHonor(IAICertification.Models.User user, IAICertification.Models.CaseMaking caseMaking, List<IAICertification.Models.Case> cases)
		{
			int count = cases.Where((IAICertification.Models.Case x) => x.CaseReviews.Count() > 0 && x.CaseReviews.OrderByDescending((CaseReview y) => y.ReviewDate).FirstOrDefault().Status == 1).Count();
			UserTypeDetail temp = user.UserTypeDetails.Where(delegate (UserTypeDetail x)
			{
				if (x.UserType.Name.ToLower() == "pembuat soal")
				{
					int? caseRoleId = x.CaseRoleId;
					int caseRoleId2 = caseMaking.CaseRoleId;
					if (caseRoleId.GetValueOrDefault() == caseRoleId2 && caseRoleId.HasValue && x.CaseTypeId == caseMaking.CaseTypeId)
					{
						return x.CertificationId == caseMaking.Course.CertificationId;
					}
				}
				return false;
			}).FirstOrDefault();
			return (double)((temp == null) ? 0m : (temp.Cost * (decimal)count));
		}

		public double GetHonorReviewer(IAICertification.Models.User user, IAICertification.Models.CaseMaking caseMaking, CaseReviewerDetail crd)
		{
			int count = (from x in crd.CaseReviews.Select((CaseReview x) => x.Case).Distinct()
						 where x.CaseReviews.Count() > 0 && x.CaseReviews.OrderByDescending((CaseReview y) => y.ReviewDate).FirstOrDefault().Status == 1
						 select x).Count();
			UserTypeDetail temp = user.UserTypeDetails.Where(delegate (UserTypeDetail x)
			{
				if (x.UserType.Name.ToLower() == "reviewer")
				{
					int? caseRoleId = x.CaseRoleId;
					int caseRoleId2 = caseMaking.CaseRoleId;
					if (caseRoleId.GetValueOrDefault() == caseRoleId2 && caseRoleId.HasValue && x.CaseTypeId == caseMaking.CaseTypeId)
					{
						return x.CertificationId == caseMaking.Course.CertificationId;
					}
				}
				return false;
			}).FirstOrDefault();
			return (double)((temp == null) ? 0m : (temp.Cost * (decimal)count));
		}
	}
}