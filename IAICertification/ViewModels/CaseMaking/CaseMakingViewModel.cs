using System.Collections.Generic;
using System.Linq;
using IAICertification.Models;

namespace IAICertification.ViewModels.CaseMaking
{
	public class CaseMakingViewModel
	{
		public List<CaseMakerDetail> CaseMakerDetails { get; set; }

		public string GetStatus(List<IAICertification.Models.Case> a, int b)
		{
			if (a.Where((IAICertification.Models.Case x) => x.CaseReviews.Count() > 0 && x.CaseReviews.OrderByDescending((CaseReview y) => y.ReviewDate).FirstOrDefault().Status == 1).Count() >= b)
			{
				return "Selesai";
			}
			return "Belum Selesai";
		}
	}
}