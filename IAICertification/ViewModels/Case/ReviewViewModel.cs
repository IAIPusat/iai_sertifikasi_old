using IAICertification.Models;

namespace IAICertification.ViewModels.Case
{

	public class ReviewViewModel
	{
		public CaseReviewerDetail reviewerDetail { get; set; }

		public IAICertification.Models.Case caseToReview { get; set; }

		public bool editable { get; set; }

		public string Notes { get; set; }
	}
}