using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.WebServices;

namespace IAICertification.ViewModels.Marking
{

	public class DetailViewModel
	{
		private MemberWebService memberWebService;

		private CertificationRepository certificationRepository;

		private ExamScheduleRegistrationRepository examScheduleRegistrationRepository;

		private CaseSettingRepository caseSettingRepository;

		private ExamCaseRepository examCaseRepository;

		private ExamScoreRepository examScoreRepository;

		public List<ExamCorrector> ExamCorrectors { get; set; }

		public List<IAICertification.Models.User> Correctors { get; set; }

		public HttpRequestBase Request { get; set; }

		public List<IAICertification.Models.Member> Members { get; set; }

		public DetailViewModel()
		{
			memberWebService = MemberWebService.GetInstance();
			certificationRepository = CertificationRepository.GetInstance();
			examScheduleRegistrationRepository = ExamScheduleRegistrationRepository.GetInstance();
			caseSettingRepository = CaseSettingRepository.GetInstance();
			examCaseRepository = ExamCaseRepository.GetInstance();
			examScoreRepository = ExamScoreRepository.GetInstance();
		}

		public string GetExamMemberId(string memberId, int certificationId, IAICertification.Models.ExamScheduleRegistration examScheduleRegistration)
		{
			return (from x in certificationRepository.GetMembers((CertificationMember x) => x.MemberId == memberId && x.CertificationId == certificationId)
					where examScheduleRegistration.Date >= x.Date && examScheduleRegistration.Date <= x.Date.AddYears(x.Certification.Duration)
					select x).LastOrDefault().ExamMemberId;
		}

		public IAICertification.Models.Member GetMember(string email)
		{
			return Members.Where((IAICertification.Models.Member x) => x.EmailIAI == email).FirstOrDefault();
		}

		public async Task<IAICertification.Models.Member> GetMemberIn(string email)
		{
			return await memberWebService.GetMember(Request, email);
		}

		public int GetScoreByCorrector(int scheduleId, string memberId, int userId)
		{
			int courseId = examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleLocation.ExamScheduleId == scheduleId).FirstOrDefault().ExamScheduleLocation.ExamSchedule.CourseId;
			ExamCase tempExamCase = examCaseRepository.Get((ExamCase x) => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId).FirstOrDefault();
			List<CaseSettingDetail> caseSettings = (from x in caseSettingRepository.Get((IAICertification.Models.CaseSetting x) => x.CourseId == courseId)
													where (x.ValidTo.HasValue && tempExamCase != null && x.ValidTo > tempExamCase.GeneratedAt) || !x.ValidTo.HasValue
													orderby x.Id
													select x).FirstOrDefault().CaseSettingDetails.ToList();
			float totalDuration = caseSettings.Sum((CaseSettingDetail x) => x.Duration);
			float score = 0f;
			foreach (CaseType it in caseSettings.Select((CaseSettingDetail x) => x.CaseType).Distinct().ToList())
			{
				float total = 0f;
				List<ExamCase> examCases = examCaseRepository.Get((ExamCase x) => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId && x.Case.CaseMakerDetail.CaseMaking.CaseTypeId == it.Id).ToList();
				float duration = caseSettings.Where((CaseSettingDetail x) => x.CaseTypeId == it.Id).FirstOrDefault().Duration;
				foreach (ExamCase item in examCases)
				{
					if (item.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "pilihan ganda")
					{
						total += (float)((item.ExamAnswers.Where((ExamAnswer x) => x.MemberId == memberId).Count() > 0) ? ((item.Case.CaseChoiceId == item.ExamAnswers.Where((ExamAnswer x) => x.MemberId == memberId).LastOrDefault().AnswerChoiceId) ? 100 : 0) : 0);
						continue;
					}
					int id = item.Id;
					if (examScoreRepository.Get((IAICertification.Models.ExamScore x) => x.ExamCaseId == id && x.MemberId == memberId && x.CorrectorId == userId).Count() <= 0)
					{
						return -1;
					}
					total += (float)((examScoreRepository.Get((IAICertification.Models.ExamScore x) => x.MemberId == memberId && x.ExamCaseId == id && x.CorrectorId == userId).Count() > 0) ? (from x in examScoreRepository.Get((IAICertification.Models.ExamScore x) => x.MemberId == memberId && x.ExamCaseId == id && x.CorrectorId == userId)
																																																orderby x.Date
																																																select x).FirstOrDefault().Score : 0);
				}
				score += total / (float)examCases.Count() * (duration / totalDuration);
			}
			return (int)Math.Ceiling(score);
		}

		public double GetHonor(IAICertification.Models.User user, IAICertification.Models.ExamSchedule examSchedule, string memberId)
		{
			int caseCount = (from x in examScoreRepository.Get((IAICertification.Models.ExamScore x) => x.CorrectorId == user.Id && x.MemberId == memberId)
							 select x.ExamCase).Distinct().Count();
			double rate = (double)user.UserTypeDetails.Where((UserTypeDetail x) => x.UserType.Name.ToLower() == "korektor" && x.CaseRole.Name.ToLower() == "soal ujian" && x.CaseType.Name.ToLower() != "pilihan ganda").FirstOrDefault().Cost;
			return (double)caseCount * rate;
		}
	}
}