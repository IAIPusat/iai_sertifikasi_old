using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using IAICertification.Extensions;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.WebServices;

namespace IAICertification.ViewModels.ExamScore
{

	public class ApprovalViewModel
	{
		private MemberWebService memberWebService;

		private CertificationRepository certificationRepository;

		private MembershipStatusRepository membershipStatusRepository;

		private ExamScheduleRegistrationRepository examScheduleRegistrationRepository;

		private ExamCaseRepository examCaseRepository;

		private CaseSettingRepository caseSettingRepository;

		private ExamScoreRepository examScoreRepository;

		private ExamScheduleRepository examScheduleRepository;

		private ExamCorrectorRepository examCorrectorRepository;

		private ExamResultRepository examResultRepository;

		public List<IAICertification.Models.Certification> Certifications { get; set; }

		public Dictionary<int, string> Statuses { get; set; }

		public List<IAICertification.Models.Period> Periods { get; set; }

		public List<Course> Courses { get; set; }

		public List<Location> Locations { get; set; }

		public IEnumerable<ExamScheduleRegistrationDetail> ExamScheduleRegistrationDetails { get; set; }

		public List<IAICertification.Models.Member> Members { get; set; }

		public int TotalCount { get; set; }

		public int CurrentPage { get; set; }

		public Dictionary<int, ScoreDetail> ScoreDetail { get; set; }

		public Dictionary<int, string> ChoiceScore { get; set; }

		public Dictionary<int, string> EssayScore { get; set; }

		public Dictionary<int, string> CasesScore { get; set; }

		public HttpRequestBase Request { get; set; }

		public ApprovalViewModel()
		{
			memberWebService = MemberWebService.GetInstance();
			certificationRepository = CertificationRepository.GetInstance();
			membershipStatusRepository = MembershipStatusRepository.GetInstance();
			examScheduleRegistrationRepository = ExamScheduleRegistrationRepository.GetInstance();
			examCaseRepository = ExamCaseRepository.GetInstance();
			caseSettingRepository = CaseSettingRepository.GetInstance();
			examScoreRepository = ExamScoreRepository.GetInstance();
			examScheduleRepository = ExamScheduleRepository.GetInstance();
			examCorrectorRepository = ExamCorrectorRepository.GetInstance();
			examResultRepository = ExamResultRepository.GetInstance();
		}

		public string GetStatus(int courseId)
		{
			IEnumerable<ExamResultVerification> yudisiums = from x in examScoreRepository.GetVerifications((ExamResultVerification x) => (from z in x.ExamResultVerificationDetails
																																		  select z.ExamScheduleRegistrationDetail into y
																																		  where y.Id == courseId
																																		  select y).Count() > 0)
															orderby x.Date
															select x;
			int status = ((yudisiums.Count() <= 0) ? 3 : yudisiums.LastOrDefault().Approved);
			Enums.ApprovalStatus approvalStatus = (Enums.ApprovalStatus)status;
			return approvalStatus.ToString().Replace("_", " ");
		}

		public string GetYudisiumDate(int courseId)
		{
			List<ExamResultVerification> yudisiums = (from x in examScoreRepository.GetVerifications((ExamResultVerification x) => (from z in x.ExamResultVerificationDetails
																																	select z.ExamScheduleRegistrationDetail into y
																																	where y.Id == courseId
																																	select y).Count() > 0)
													  orderby x.Date
													  select x).ToList();
			if (yudisiums.Count() > 0)
			{
				return yudisiums.LastOrDefault().Date.ToString("dd MMMM yyyy");
			}
			return "-";
		}

		public string GetExamMemberId(string memberId, int certificationId, IAICertification.Models.ExamScheduleRegistration examScheduleRegistration)
		{
			return (from x in certificationRepository.GetMembers((CertificationMember x) => x.MemberId == memberId && x.CertificationId == certificationId && examScheduleRegistration.Date >= x.Date)
					where examScheduleRegistration.Date <= x.Date.AddYears(x.Certification.Duration)
					select x).LastOrDefault().ExamMemberId;
		}

		public string GetMembershipStatus(int count)
		{
			return membershipStatusRepository.Get((MembershipStatu x) => x.Count == count).FirstOrDefault().Name;
		}

		public IAICertification.Models.Member GetMember(string email)
		{
			return Members.Where((IAICertification.Models.Member x) => x.EmailIAI == email).FirstOrDefault();
		}

		public async Task GetMemberIn(string email)
		{
			List<IAICertification.Models.Member> members = Members;
			members.Add(await memberWebService.GetMember(Request, email));
		}

		public async Task AddChoiceScore(int detailId, int scheduleId, string memberId, int caseTypeId)
		{
			Dictionary<int, string> choiceScore = ChoiceScore;
			choiceScore.Add(detailId, await GetScoreAsync(scheduleId, memberId, caseTypeId));
		}

		public async Task AddEssayScore(int detailId, int scheduleId, string memberId, int caseTypeId)
		{
			Dictionary<int, string> essayScore = EssayScore;
			essayScore.Add(detailId, await GetScoreAsync(scheduleId, memberId, caseTypeId));
		}

		public async Task AddCasesScore(int detailId, int scheduleId, string memberId, int caseTypeId)
		{
			Dictionary<int, string> casesScore = CasesScore;
			casesScore.Add(detailId, await GetScoreAsync(scheduleId, memberId, caseTypeId));
		}

		public string GetScore(int scheduleId, string memberId, int caseTypeId)
		{
			IAICertification.Models.ExamResult examResult = (from x in examResultRepository.Get((IAICertification.Models.ExamResult x) => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId)
															 orderby x.Id
															 select x).LastOrDefault();
			if (examResult == null)
			{
				return "N/A";
			}
			if (caseTypeId < 0)
			{
				return examResult.TotalScore.ToString();
			}
			IAICertification.Models.ExamSchedule examSchedule = examScheduleRepository.Find(scheduleId);
			int maxScore = 0;
			List<IAICertification.Models.User> users = new List<IAICertification.Models.User>();
			users.Add(new IAICertification.Models.User
			{
				Id = -1
			});
			List<ExamCorrector> examCorrectors = examCorrectorRepository.Get((ExamCorrector x) => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId).ToList();
			ExamCorrector temp = examCorrectors.LastOrDefault();
			List<IAICertification.Models.User> correctors = ((examCorrectors.Count() == (from x in examSchedule.Course.CourseHistories
																						 where (x.ValidTo.HasValue && temp != null && x.ValidTo > temp.GeneratedAt) || !x.ValidTo.HasValue
																						 orderby x.Id
																						 select x).FirstOrDefault().CorrectorCount) ? examCorrectors.Select((ExamCorrector x) => x.User).Distinct().ToList() : new List<IAICertification.Models.User>());
			correctors = ((correctors.Count() > 0) ? correctors : users.ToList());
			foreach (IAICertification.Models.User i in correctors)
			{
				int courseId = examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleLocation.ExamScheduleId == scheduleId).FirstOrDefault().ExamScheduleLocation.ExamSchedule.CourseId;
				ExamCase tempExamCase = examCaseRepository.Get((ExamCase x) => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId).FirstOrDefault();
				List<CaseSettingDetail> caseSettings = (from x in caseSettingRepository.Get((IAICertification.Models.CaseSetting x) => x.CourseId == courseId)
														where (x.ValidTo.HasValue && tempExamCase != null && x.ValidTo > tempExamCase.GeneratedAt) || !x.ValidTo.HasValue
														orderby x.Id
														select x).FirstOrDefault().CaseSettingDetails.ToList();
				float totalDuration = caseSettings.Sum((CaseSettingDetail x) => x.Duration);
				List<CaseType> types = (from x in caseSettings
										select x.CaseType into x
										where caseTypeId < 0 || x.Id == caseTypeId
										select x).Distinct().ToList();
				if (types.Count() <= 0)
				{
					return "N/A";
				}
				float score = 0f;
				foreach (CaseType it in types)
				{
					float total = 0f;
					List<ExamCase> examCases = examCaseRepository.Get((ExamCase x) => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId && x.Case.CaseMakerDetail.CaseMaking.CaseTypeId == it.Id).ToList();
					float duration = caseSettings.Where((CaseSettingDetail x) => x.CaseTypeId == it.Id).FirstOrDefault().Duration;
					foreach (ExamCase item in examCases)
					{
						if (item.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "pilihan ganda")
						{
							total += (float)((item.ExamAnswers.Where((ExamAnswer x) => x.MemberId == memberId).Count() > 0) ? ((item.Case.CaseChoiceId == item.ExamAnswers.Where((ExamAnswer x) => x.MemberId == memberId).LastOrDefault().AnswerChoiceId) ? 100 : 0) : 0);
						}
						else if (i.Id > -1)
						{
							int id = item.Id;
							int userid = i.Id;
							if (examScoreRepository.Get((IAICertification.Models.ExamScore x) => x.ExamCaseId == id && x.MemberId == memberId && x.CorrectorId == userid).Count() <= 0)
							{
								return "N/A";
							}
							total += (float)((examScoreRepository.Get((IAICertification.Models.ExamScore x) => x.MemberId == memberId && x.ExamCaseId == id && x.CorrectorId == userid).Count() > 0) ? (from x in examScoreRepository.Get((IAICertification.Models.ExamScore x) => x.MemberId == memberId && x.ExamCaseId == id && x.CorrectorId == userid)
																																																		orderby x.Date
																																																		select x).LastOrDefault().Score : 0);
						}
					}
					score += total / (float)examCases.Count() * (duration / totalDuration);
				}
				maxScore = ((maxScore < (int)Math.Ceiling(score)) ? ((int)Math.Ceiling(score)) : maxScore);
			}
			return maxScore.ToString();
		}

		public Task<string> GetScoreAsync(int scheduleId, string memberId, int caseTypeId)
		{
			return Task.Run(delegate
			{
				DatabaseRepository databaseRepository = new DatabaseRepository();
				IAICertification.Models.ExamResult examResult = (from x in databaseRepository.ExamResults
																 where x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId
																 orderby x.Id
																 select x).ToList().LastOrDefault();
				if (examResult == null)
				{
					return "N/A";
				}
				if (caseTypeId < 0)
				{
					return examResult.TotalScore.ToString();
				}
				IAICertification.Models.ExamSchedule examSchedule = databaseRepository.ExamSchedules.Find(scheduleId);
				int num = 0;
				List<IAICertification.Models.User> source = new List<IAICertification.Models.User>
				{
				new IAICertification.Models.User
				{
					Id = -1
				}
				};
				List<ExamCorrector> source2 = databaseRepository.ExamCorrectors.Where((ExamCorrector x) => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId).ToList();
				ExamCorrector temp = source2.LastOrDefault();
				List<IAICertification.Models.User> list = ((source2.Count() == (from x in examSchedule.Course.CourseHistories
																				where (x.ValidTo.HasValue && temp != null && x.ValidTo > temp.GeneratedAt) || !x.ValidTo.HasValue
																				orderby x.Id
																				select x).FirstOrDefault().CorrectorCount) ? source2.Select((ExamCorrector x) => x.User).Distinct().ToList() : new List<IAICertification.Models.User>());
				list = ((list.Count() > 0) ? list : source.ToList());
				foreach (IAICertification.Models.User current in list)
				{
					int courseId = databaseRepository.ExamScheduleRegistrationDetails.Where((ExamScheduleRegistrationDetail x) => x.ExamScheduleLocation.ExamScheduleId == scheduleId).FirstOrDefault().ExamScheduleLocation.ExamSchedule.CourseId;
					ExamCase tempExamCase = databaseRepository.ExamCases.Where((ExamCase x) => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId).FirstOrDefault();
					List<CaseSettingDetail> source3 = (from x in databaseRepository.CaseSettings.Where((IAICertification.Models.CaseSetting x) => x.CourseId == courseId).ToList()
													   where (x.ValidTo.HasValue && tempExamCase != null && x.ValidTo > tempExamCase.GeneratedAt) || !x.ValidTo.HasValue
													   orderby x.Id
													   select x).FirstOrDefault().CaseSettingDetails.ToList();
					float num2 = source3.Sum((CaseSettingDetail x) => x.Duration);
					List<CaseType> list2 = (from x in source3
											select x.CaseType into x
											where caseTypeId < 0 || x.Id == caseTypeId
											select x).Distinct().ToList();
					if (list2.Count() <= 0)
					{
						return "N/A";
					}
					float num3 = 0f;
					foreach (CaseType it in list2)
					{
						float num4 = 0f;
						List<ExamCase> list3 = databaseRepository.ExamCases.Where((ExamCase x) => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId && x.Case.CaseMakerDetail.CaseMaking.CaseTypeId == it.Id).ToList();
						float num5 = source3.Where((CaseSettingDetail x) => x.CaseTypeId == it.Id).FirstOrDefault().Duration;
						foreach (ExamCase current2 in list3)
						{
							if (current2.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "pilihan ganda")
							{
								num4 += (float)((current2.ExamAnswers.Where((ExamAnswer x) => x.MemberId == memberId).Count() > 0) ? ((current2.Case.CaseChoiceId == current2.ExamAnswers.Where((ExamAnswer x) => x.MemberId == memberId).LastOrDefault().AnswerChoiceId) ? 100 : 0) : 0);
							}
							else if (current.Id > -1)
							{
								int id = current2.Id;
								int userid = current.Id;
								IAICertification.Models.ExamScore examScore = (from x in databaseRepository.ExamScores
																			   where x.MemberId == memberId && x.ExamCaseId == id && x.CorrectorId == userid
																			   orderby x.Date descending
																			   select x).FirstOrDefault();
								if (examScore == null)
								{
									return "N/A";
								}
								num4 += (float)(examScore?.Score ?? 0);
							}
						}
						num3 += num4 / (float)list3.Count() * (num5 / num2);
					}
					num = ((num < (int)Math.Ceiling(num3)) ? ((int)Math.Ceiling(num3)) : num);
				}
				return num.ToString();
			});
		}

		public string IsPass(int scheduleId, string memberId)
		{
			IAICertification.Models.ExamResult examResult = (from x in examResultRepository.Get((IAICertification.Models.ExamResult x) => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId)
															 orderby x.Id
															 select x).LastOrDefault();
			if (examResult == null)
			{
				return "N/A";
			}
			if (examResult.IsPass != 1)
			{
				return "Belum Lulus";
			}
			return "Lulus";
		}

		public string GetGraduationStatus(int scheduleId, string memberId)
		{
			return IsPass(scheduleId, memberId);
		}
	}
}