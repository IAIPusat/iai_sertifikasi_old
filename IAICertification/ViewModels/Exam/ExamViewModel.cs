using IAICertification.Models;
using IAICertification.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;

namespace IAICertification.ViewModels.Exam
{
    public class ExamViewModel
    {
        ExamAnswerRepository examAnswerRepository;

        public ExamViewModel()
        {
            examAnswerRepository = ExamAnswerRepository.GetInstance();
        }

        public ExamScheduleRegistrationDetail registrationDetail { get; set; }
        //public ExamCaseHeader caseHeader { get; set; }
        public List<ExamCase> cases { get; set; }

        public ExamCase Case { get; set; }

        public DateTime end { get; set; }

        public Models.Member Member { get; set; }

        public string StudentAnswerNotChoice { get; set; }
        
        public List<AnswerChoice> StudentAnswerChoices { get; set; }

        public bool GetStudentAnswer(int choiceId, int caseId)
        {
            return StudentAnswerChoices.Where(x => x.ChoiceId == choiceId).FirstOrDefault().IsCorrect;
        }

        public async Task<bool> GetStudentAnswerAsync(int choiceId, int caseId)
        {
            string memberId = Member.Id;

            return (await examAnswerRepository.GetAsync(x => x.AnswerChoiceId == choiceId &&
                                    x.ExamCaseId == caseId &&
                                    x.MemberId == memberId)).Count() > 0;
        }

        public string GetStudentAnswer(int caseId)
        {
            return StudentAnswerNotChoice;
            //string memberId = Member.Id;

            //ExamAnswer examAnswer = examAnswerRepository.Get(x => x.MemberId == memberId &&
            //                            x.ExamCaseId == caseId).FirstOrDefault();

            //return examAnswer == null ? "" : examAnswer.Answer;
        }
        
        public async Task<string> GetStudentAnswerAsync(int caseId)
        {
            string memberId = Member.Id;

            ExamAnswer examAnswer = (await examAnswerRepository.GetAsync(x => x.MemberId == memberId &&
                                        x.ExamCaseId == caseId)).FirstOrDefault();

            return examAnswer == null ? "" : examAnswer.Answer;
        }
    }

    public class AnswerChoice
    {
        public int ChoiceId { get; set; }

        public bool IsCorrect { get; set; }
    }
}