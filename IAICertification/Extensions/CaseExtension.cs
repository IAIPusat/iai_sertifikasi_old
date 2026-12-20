using System.Linq;
using IAICertification.Models;
using IAICertification.Repositories;

namespace IAICertification.Extensions
{
	public static class CaseExtension
	{
		public static string CaseStatus(this Case self)
		{
			if (self.CaseReviews.Count != 0)
			{
				return ((Enums.CaseStatusDesc)self.CaseReviews.OrderBy((CaseReview x) => x.ReviewDate).LastOrDefault().Status).ToString();
			}
			return "-";
		}

		public static int CaseIndex(this Case self)
		{
			CaseMakingRepository caseMakingRepository = CaseMakingRepository.GetInstance();
			CaseMakerDetail cmd = caseMakingRepository.GetCaseMakerDetail((CaseMakerDetail x) => x.Id == self.CaseMakerDetailId).FirstOrDefault();
			int before = caseMakingRepository.GetCaseMakerDetail((CaseMakerDetail x) => x.Id < cmd.Id && x.CaseMakingId == cmd.CaseMakingId).Sum((CaseMakerDetail x) => x.Count);
			int index = cmd.Cases.ToList().FindIndex((Case x) => x.Id == self.Id);
			return before + index;
		}
	}
}