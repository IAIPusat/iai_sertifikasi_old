using System;
using System.Linq;
using IAICertification.Models;

namespace IAICertification.ViewModels.CaseMaking
{

	public class CaseReviewDetailViewModel
	{
		public CaseReviewerDetail reviewerDetail { get; set; }

		public int Skip { get; set; }

		public DateTime? GetEndRevisionDate(IAICertification.Models.Case c)
		{
			if (c.CaseReviews.Count() <= 0)
			{
				return null;
			}
			DateTime end = c.CaseReviews.OrderByDescending((CaseReview x) => x.ReviewDate).FirstOrDefault().ReviewDate.AddDays(14.0);
			if (c.CaseMakerDetail.EndDate < end)
			{
				return c.CaseMakerDetail.EndDate;
			}
			return end;
		}
	}
}