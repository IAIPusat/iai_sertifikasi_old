// IAICertification, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null
// IAICertification.Controllers.APIController
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using IAICertification.Controllers;
using IAICertification.Models;
using IAICertification.Repositories;

public class APIController : BaseController
{
	private YudisiumRepository yudisiumRepository;

	private ExamScoreRepository examScoreRepository;

	private CaseSettingRepository caseSettingRepository;

	private ExamCaseRepository examCaseRepository;

	private ExamScheduleRegistrationRepository examScheduleRegistrationRepository;

	private ExamScheduleRepository examScheduleRepository;

	private ExamCorrectorRepository examCorrectorRepository;

	private ExamResultRepository examResultRepository;

	public APIController()
	{
		yudisiumRepository = YudisiumRepository.GetInstance();
		examScoreRepository = ExamScoreRepository.GetInstance();
		caseSettingRepository = CaseSettingRepository.GetInstance();
		examCaseRepository = ExamCaseRepository.GetInstance();
		examScheduleRegistrationRepository = ExamScheduleRegistrationRepository.GetInstance();
		examScheduleRepository = ExamScheduleRepository.GetInstance();
		examCorrectorRepository = ExamCorrectorRepository.GetInstance();
		examResultRepository = ExamResultRepository.GetInstance();
	}

	public string GetScore(int scheduleId, string memberId)
	{
		ExamResult examResult = (from x in examResultRepository.Get((ExamResult x) => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId)
								 orderby x.Id
								 select x).LastOrDefault();
		if (examResult == null)
		{
			return "N/A";
		}
		return examResult.TotalScore.ToString();
	}

	public string IsPass(int scheduleId, string memberId)
	{
		ExamResult examResult = (from x in examResultRepository.Get((ExamResult x) => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId)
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

	public ActionResult GetMemberCertification(string memberId)
	{
		try
		{
			List<Certification> certifications = (from x in examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleRegistration.MemberId == memberId)
												  select x.ExamScheduleLocation.ExamSchedule.Course.Certification).ToList();
			Dictionary<Certification, string> result = new Dictionary<Certification, string>();
			foreach (Certification item in certifications)
			{
				int flag = 0;
				foreach (Course item2 in item.Courses.ToList())
				{
					List<Yudisium> yudisiums = (from x in (from x in examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleRegistration.MemberId == memberId && x.ExamScheduleLocation.ExamSchedule.CourseId == item2.Id).ToList()
														   where IsPass(x.ExamScheduleLocation.ExamScheduleId, memberId) == "Lulus"
														   where (from y in x.Yudisiums
																  orderby y.Date descending
																  where y.Approved == 1
																  select y).Count() > 0
														   select x).SelectMany((ExamScheduleRegistrationDetail x) => x.Yudisiums)
												orderby x.Date descending
												select x).ToList();
					if (yudisiums.Count() <= 0)
					{
						flag = 1;
					}
				}
				if (flag == 0)
				{
					Yudisium yudisium = (from x in examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleRegistration.MemberId == memberId && x.ExamScheduleLocation.ExamSchedule.Course.CertificationId == item.Id).SelectMany((ExamScheduleRegistrationDetail x) => x.Yudisiums)
										 orderby x.Date descending
										 select x).FirstOrDefault();
					result.Add(item, yudisium.Date.ToString("dd MMMM yyyy"));
				}
			}
			var res = result.Select((KeyValuePair<Certification, string> x) => new
			{
				IdSertifikasi = x.Key.Id,
				NamaSertifikasi = x.Key.Name,
				TanggalLulus = x.Value
			});
			return Content(JsonSerialize(new
			{
				status = new
				{
					Code = 200,
					Message = "success"
				},
				data = JsonSerialize(res)
			}), "application/json");
		}
		catch (Exception e)
		{
			return Content(JsonSerialize(new
			{
				status = new
				{
					Code = 500,
					Message = "error"
				},
				data = e.Message
			}), "application/json");
		}
	}
}
