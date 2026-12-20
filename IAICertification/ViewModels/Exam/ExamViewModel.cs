using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using IAICertification.Models;
using IAICertification.Repositories;

namespace IAICertification.ViewModels.Exam
{

	public class ExamViewModel
	{
		private ExamAnswerRepository examAnswerRepository;

		public ExamScheduleRegistrationDetail registrationDetail { get; set; }

		public List<ExamCase> cases { get; set; }

		public ExamCase Case { get; set; }

		public DateTime end { get; set; }

		public IAICertification.Models.Member Member { get; set; }

		public string StudentAnswerNotChoice { get; set; }

		public List<AnswerChoice> StudentAnswerChoices { get; set; }

		public ExamViewModel()
		{
			examAnswerRepository = ExamAnswerRepository.GetInstance();
		}

		public bool GetStudentAnswer(int choiceId, int caseId)
		{
			return StudentAnswerChoices.Where((AnswerChoice x) => x.ChoiceId == choiceId).FirstOrDefault().IsCorrect;
		}

		public async Task<bool> GetStudentAnswerAsync(int choiceId, int caseId)
		{
			string memberId = Member.Id;
			return (await examAnswerRepository.GetAsync((ExamAnswer x) => x.AnswerChoiceId == (int?)choiceId && x.ExamCaseId == caseId && x.MemberId == memberId)).Count() > 0;
		}

		public string GetStudentAnswer(int caseId)
		{
			return StudentAnswerNotChoice;
		}

		public async Task<string> GetStudentAnswerAsync(int caseId)
		{
			string memberId = Member.Id;
			ExamAnswer examAnswer = (await examAnswerRepository.GetAsync((ExamAnswer x) => x.MemberId == memberId && x.ExamCaseId == caseId)).FirstOrDefault();
			return (examAnswer == null) ? "" : examAnswer.Answer;
		}
	}
}