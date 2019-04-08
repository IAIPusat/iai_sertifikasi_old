using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.ExamScore
{
    public class CreateViewModel
    {
        public int ExamScheduleRegistrationId { get; set; }

        public string MemberId { get; set; }

        public string MemberName { get; set; }

        public List<Models.ExamCase> EssayCases { get; set; }

        public List<Models.ExamAnswer> EssayAnswers { get; set; }

        public List<Models.ExamCase> CasesCases { get; set; }

        public List<Models.ExamAnswer> CasesAnswers { get; set; }

        public Dictionary<int, int> EssayScores { get; set; }

        public Dictionary<int, int> CasesScores { get; set; }

        public int USERID;
    }
}