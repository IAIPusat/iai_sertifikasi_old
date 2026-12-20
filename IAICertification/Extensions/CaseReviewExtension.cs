using IAICertification.Models;

namespace IAICertification.Extensions
{

	public static class CaseReviewExtension
	{
		public static Enums.CaseStatusDesc CaseStatus(this CaseReview self)
		{
			return (Enums.CaseStatusDesc)self.Status;
		}
	}
}