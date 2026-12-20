using System.Collections.Generic;

namespace IAICertification.Models
{

	public class FinalScore
	{
		public int Id { get; set; }

		public int TotalScore { get; set; }

		public int PassingGrade { get; set; }

		public virtual ICollection<FinalScoreDetail> FinalScoreDetails { get; set; }

		public FinalScore()
		{
			FinalScoreDetails = new HashSet<FinalScoreDetail>();
		}
	}
}