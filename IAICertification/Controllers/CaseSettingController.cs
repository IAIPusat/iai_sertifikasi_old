// IAICertification, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null
// IAICertification.Controllers.CaseSettingController
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Controllers;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.CaseSetting;

public class CaseSettingController : BaseController
{
	private CertificationRepository certificationRepository;

	private CaseTypeRepository caseTypeRepository;

	private CaseDifficultyRepository caseDifficultyRepository;

	private CaseSettingRepository caseSettingRepository;

	private ExamScheduleRepository examScheduleRepository;

	private CaseRepository caseRepository;

	private ExamCaseRepository examCaseRepository;

	private SyllabusRepository syllabusRepository;

	private ExamScheduleRegistrationRepository examScheduleRegistrationRepository;

	public CaseSettingController()
	{
		certificationRepository = CertificationRepository.GetInstance();
		caseTypeRepository = CaseTypeRepository.GetInstance();
		caseDifficultyRepository = CaseDifficultyRepository.GetInstance();
		caseSettingRepository = CaseSettingRepository.GetInstance();
		examScheduleRepository = ExamScheduleRepository.GetInstance();
		caseRepository = CaseRepository.GetInstance();
		examCaseRepository = ExamCaseRepository.GetInstance();
		syllabusRepository = SyllabusRepository.GetInstance();
		examScheduleRegistrationRepository = ExamScheduleRegistrationRepository.GetInstance();
	}

	[AuthorizeUser(Type = "Admin")]
	public ActionResult Index()
	{
		IndexViewModel data = new IndexViewModel
		{
			CaseSettings = caseSettingRepository.Get()
		};
		return View(data);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Admin")]
	public ActionResult Index(IndexViewModel data)
	{
		if (base.ModelState.IsValid && data.Ids.Where((KeyValuePair<int, bool> t) => t.Value).Count() > 0)
		{
			base.Session[Key.CASE_SETTING_IDS] = data.Ids.Where((KeyValuePair<int, bool> t) => t.Value).ToDictionary((KeyValuePair<int, bool> t) => t.Key, (KeyValuePair<int, bool> t) => t.Value);
			return ResponseJson("redirect", base.Url.Action("Edit"));
		}
		return ResponseJson("redirect", base.Url.Action("Index"));
	}

	[AuthorizeUser(Type = "Admin")]
	public ActionResult Create()
	{
		CreateViewModel data = new CreateViewModel
		{
			Certifications = certificationRepository.Get(),
			CaseTypes = caseTypeRepository.Get(),
			CaseDifficulties = caseDifficultyRepository.Get()
		};
		return View(data);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Admin")]
	public ActionResult Create(CaseSetting data)
	{
		CaseSetting c = caseSettingRepository.Get((CaseSetting x) => x.CourseId == data.CourseId && x.ValidTo == null).LastOrDefault();
		if (c != null)
		{
			return ResponseJson("error", "Pengaturan soal untuk subjek ujian " + c.Course.Name.ToLower() + " sudah ada");
		}
		int error = 1;
		if (error < 0)
		{
			return ResponseJson("error", "Soal yang tersedia tidak mencukupi");
		}
		caseSettingRepository.Add(data);
		DateTime now = DateTime.Now.Date;
		List<ExamSchedule> examSchedules = examScheduleRepository.Get((ExamSchedule x) => x.ExamDate >= now && x.CourseId == data.CourseId).ToList();
		foreach (ExamSchedule item in examSchedules)
		{
			int duration = data.CaseSettingDetails.Sum((CaseSettingDetail x) => x.Duration);
			item.EndTime = item.StartTime.Add(new TimeSpan(0, duration, 0));
			examScheduleRepository.Update(item);
		}
		return ResponseJson("successAndRedirect", "Pengaturan soal telah disimpan", base.Url.Action("Index"));
	}

	[AuthorizeUser(Type = "Admin")]
	public int GenerateExamCase(CaseSetting data)
	{
		List<ExamCase> caseToAdd = new List<ExamCase>();
		DateTime today = DateTime.Now.Date;
		DateTime todayTime = DateTime.Now;
		List<ExamSchedule> examschedules = examScheduleRepository.Get((ExamSchedule x) => x.CourseId == data.CourseId && x.ExamDate > today).ToList();
		List<ExamCase> removed = examCaseRepository.Get((ExamCase x) => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.CourseId == data.CourseId && x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.ExamDate > today).ToList();
		examCaseRepository.Delete(removed);
		Random rand = new Random();
		int approve = 1;
		List<Case> cases = (from x in caseRepository.Get((Case x) => x.CaseMakerDetail.CaseMaking.CourseId == data.CourseId && x.CaseReviews.Count() > 0 && x.CaseMakerDetail.CaseMaking.CaseRole.Name.ToLower() == "soal ujian")
							where x.CaseReviews.OrderBy((CaseReview y) => y.ReviewDate).LastOrDefault().Status == approve
							where x.EfectiveStartDate.HasValue && x.EfectiveStartDate.Value <= DateTime.Now.Date
							where !x.EfectiveEndDate.HasValue || (x.EfectiveEndDate.HasValue && x.EfectiveEndDate >= DateTime.Now.Date)
							where !x.ExpiredDate.HasValue || (x.ExpiredDate.HasValue && x.ExpiredDate >= DateTime.Now.Date)
							where x.ExamCases.Select((ExamCase y) => y.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule).Distinct().Count() < (x.Duration ?? 0)
							select x).ToList();
		foreach (ExamSchedule i in examschedules.ToList())
		{
			foreach (ExamScheduleRegistrationDetail j in i.ExamScheduleLocations.SelectMany((ExamScheduleLocation x) => x.ExamScheduleRegistrationDetails).ToList())
			{
				List<Case> tempCases = new List<Case>(cases);
				foreach (CaseSettingDetail k in data.CaseSettingDetails.ToList())
				{
					foreach (CaseSettingDetailDifficulty l in k.CaseSettingDetailDifficulties.ToList())
					{
						for (int m = 0; m < l.CaseCount; m++)
						{
							List<Case> temp = tempCases.Where((Case x) => x.CaseMakerDetail.CaseMaking.CaseTypeId == k.CaseTypeId && x.CaseDifficultyId == l.CaseDifficultyId).ToList();
							int count = temp.Select((Case x) => x.SyllabusSubMaterial.Syllabu).Distinct().Count();
							if (count <= 0)
							{
								return -1;
							}
							Syllabu syllabus = (from x in temp.Select((Case x) => x.SyllabusSubMaterial.Syllabu).Distinct()
												orderby x.Id
												select x).ElementAt(m % count);
							count = (from x in temp
									 select x.SyllabusSubMaterial into x
									 where x.SyllabusId == syllabus.Id
									 select x).Distinct().Count();
							if (count <= 0)
							{
								return -1;
							}
							int syllabus_idx = rand.Next(count);
							int subMaterialId = (from x in temp
												 select x.SyllabusSubMaterial into x
												 where x.SyllabusId == syllabus.Id
												 select x).Distinct().ElementAt(syllabus_idx).Id;
							List<Case> specCase = temp.Where((Case x) => x.SyllabusSubMaterialId == subMaterialId).ToList();
							if (specCase.Count <= 0)
							{
								return -1;
							}
							int idx = rand.Next(specCase.Count);
							Case c = specCase.ElementAt(idx);
							for (; m < l.CaseCount; m++)
							{
								if (c == GetParent(c, caseToAdd))
								{
									break;
								}
								c = GetParent(c, caseToAdd);
								caseToAdd.Add(new ExamCase
								{
									CaseId = c.Id,
									ExamScheduleRegistrationDetailId = j.Id,
									GeneratedAt = todayTime
								});
								tempCases.Remove(c);
							}
							if (m < l.CaseCount)
							{
								caseToAdd.Add(new ExamCase
								{
									CaseId = c.Id,
									ExamScheduleRegistrationDetailId = j.Id,
									GeneratedAt = todayTime
								});
								tempCases.Remove(c);
							}
						}
					}
				}
			}
		}
		todayTime = DateTime.Now;
		foreach (ExamCase item in caseToAdd)
		{
			item.GeneratedAt = todayTime;
		}
		examCaseRepository.Add(caseToAdd);
		return 0;
	}

	[AuthorizeUser(Type = "Admin")]
	public int GenerateExamCaseNew(CaseSetting data)
	{
		List<ExamCase> caseAll = new List<ExamCase>();
		DateTime today = DateTime.Now.Date;
		DateTime todayTime = DateTime.Now;
		List<ExamSchedule> examschedules = examScheduleRepository.Get((ExamSchedule x) => x.CourseId == data.CourseId && x.ExamDate > today).ToList();
		List<ExamCase> removed = (from x in examCaseRepository.Get((ExamCase x) => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.CourseId == data.CourseId && x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.ExamDate >= today)
								  where x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.ExamDate.Add(x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.StartTime) > todayTime
								  select x).ToList();
		foreach (int? item3 in removed.Select((ExamCase x) => x.ExamScheduleRegistrationDetailId).Distinct().ToList())
		{
			List<ExamCase> removedByDetail = examCaseRepository.Get((ExamCase x) => x.ExamScheduleRegistrationDetailId == item3);
			examCaseRepository.Delete(removedByDetail);
		}
		Random rand = new Random();
		int approve = 1;
		List<Case> cases = (from x in caseRepository.Get((Case x) => x.CaseMakerDetail.CaseMaking.CourseId == data.CourseId && x.CaseReviews.Count() > 0 && x.CaseMakerDetail.CaseMaking.CaseRole.Name.ToLower() == "soal ujian")
							where x.CaseReviews.OrderBy((CaseReview y) => y.ReviewDate).LastOrDefault().Status == approve
							where x.EfectiveStartDate.HasValue && x.EfectiveStartDate.Value <= DateTime.Now.Date
							where !x.EfectiveEndDate.HasValue || (x.EfectiveEndDate.HasValue && x.EfectiveEndDate >= DateTime.Now.Date)
							where !x.ExpiredDate.HasValue || (x.ExpiredDate.HasValue && x.ExpiredDate >= DateTime.Now.Date)
							where x.ExamCases.Select((ExamCase y) => y.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule).Distinct().Count() < (x.Duration ?? 0)
							select x).ToList();
		foreach (ExamSchedule i in examschedules.ToList())
		{
			List<ExamScheduleRegistrationDetail> details = i.ExamScheduleLocations.SelectMany((ExamScheduleLocation x) => x.ExamScheduleRegistrationDetails).ToList();
			foreach (ExamScheduleRegistrationDetail j in details)
			{
				ExamScheduleRegistrationDetail tempDetail = examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.Id == j.Id).FirstOrDefault();
				if (tempDetail == null || (tempDetail.ExamCases != null && tempDetail.ExamCases.Count() > 0))
				{
					continue;
				}
				List<ExamCase> caseToAdd = new List<ExamCase>();
				List<Case> tempCases = new List<Case>(cases);
				foreach (CaseSettingDetail k in data.CaseSettingDetails)
				{
					List<ExamCase> examCaseByCaseType = new List<ExamCase>();
					foreach (CaseSettingDetailDifficulty l in k.CaseSettingDetailDifficulties)
					{
						List<Case> temp = tempCases.Where((Case x) => x.CaseMakerDetail.CaseMaking.CaseTypeId == k.CaseTypeId && x.CaseDifficultyId == l.CaseDifficultyId).ToList();
						List<ExamCase> examCasesByDifficulty = new List<ExamCase>();
						int m;
						for (m = 0; m < l.CaseCount; m++)
						{
							int count = temp.Select((Case x) => x.SyllabusSubMaterial.Syllabu).Distinct().Count();
							if (count <= 0)
							{
								return -1;
							}
							Syllabu syllabus = (from x in temp.Select((Case x) => x.SyllabusSubMaterial.Syllabu).Distinct()
												orderby x.Id
												select x).ElementAt(m % count);
							count = (from x in temp
									 select x.SyllabusSubMaterial into x
									 where x.SyllabusId == syllabus.Id
									 select x).Distinct().Count();
							if (count <= 0)
							{
								return -1;
							}
							int syllabus_idx = rand.Next(count);
							int subMaterialId = (from x in temp
												 select x.SyllabusSubMaterial into x
												 where x.SyllabusId == syllabus.Id
												 select x).Distinct().ElementAt(syllabus_idx).Id;
							List<Case> specCase = temp.Where((Case x) => x.SyllabusSubMaterialId == subMaterialId).ToList();
							if (specCase.Count <= 0)
							{
								return -1;
							}
							int idx = rand.Next(specCase.Count);
							Case c = specCase.ElementAt(idx);
							List<ExamCase> examCases = GetBundle(GetParent(c), j.Id, DateTime.Now);
							if (examCases.Count() > l.CaseCount - m)
							{
								int nRemove = examCases.Count() - (l.CaseCount - m);
								List<Case> singleCase = (from x in examCasesByDifficulty
														 select caseRepository.Find(x.CaseId) into x
														 where (x.Case1 == null || x.Case1.Count() <= 0) && x.Case2 == null
														 select x).ToList();
								if (nRemove > singleCase.Count())
								{
									examCases = examCases.Take(l.CaseCount - m).ToList();
								}
								else
								{
									int n;
									for (n = 0; n < nRemove; n++)
									{
										ExamCase removedCase = examCasesByDifficulty.Where((ExamCase x) => x.CaseId == singleCase.ElementAt(n).Id).FirstOrDefault();
										if (removedCase != null)
										{
											examCasesByDifficulty.Remove(removedCase);
										}
									}
								}
							}
							examCasesByDifficulty.AddRange(examCases);
							m += examCases.Count() - 1;
							foreach (ExamCase item2 in examCases)
							{
								Case caseTemp = tempCases.Where((Case x) => x.Id == item2.CaseId).FirstOrDefault();
								if (caseTemp != null)
								{
									tempCases.Remove(caseTemp);
								}
								caseTemp = temp.Where((Case x) => x.Id == item2.CaseId).FirstOrDefault();
								if (caseTemp != null)
								{
									temp.Remove(caseTemp);
								}
							}
						}
						examCaseByCaseType.AddRange(examCasesByDifficulty);
					}
					caseToAdd.AddRange(examCaseByCaseType);
				}
				caseAll.AddRange(caseToAdd);
			}
		}
		todayTime = DateTime.Now;
		foreach (ExamCase item in caseAll)
		{
			item.GeneratedAt = todayTime;
		}
		examCaseRepository.Add(caseAll);
		return 0;
	}

	[AuthorizeUser(Type = "Admin")]
	private int Over(CaseSettingDetail detail, int difficultyId, List<ExamCase> caseToAdd)
	{
		int needs = detail.CaseSettingDetailDifficulties.Where((CaseSettingDetailDifficulty y) => y.CaseDifficultyId == difficultyId).FirstOrDefault()?.CaseCount ?? 0;
		int exists = caseToAdd.Where((ExamCase x) => caseRepository.Find(x.CaseId).CaseDifficultyId == difficultyId).Count();
		if (exists - needs >= 0)
		{
			return exists - needs;
		}
		return 0;
	}

	[AuthorizeUser(Type = "Admin")]
	private int Needs(CaseSettingDetail detail, int difficultyId, List<ExamCase> caseToAdd)
	{
		int needs = detail.CaseSettingDetailDifficulties.Where((CaseSettingDetailDifficulty y) => y.CaseDifficultyId == difficultyId).FirstOrDefault()?.CaseCount ?? 0;
		int exists = caseToAdd.Where((ExamCase x) => caseRepository.Find(x.CaseId).CaseDifficultyId == difficultyId).Count();
		if (needs - exists >= 0)
		{
			return needs - exists;
		}
		return 0;
	}

	[AuthorizeUser(Type = "Admin")]
	private List<ExamCase> GetBundle(Case c, int regisDetailId, DateTime todayTime)
	{
		List<ExamCase> temp = new List<ExamCase>();
		temp.Add(new ExamCase
		{
			CaseId = c.Id,
			ExamScheduleRegistrationDetailId = regisDetailId,
			GeneratedAt = todayTime
		});
		foreach (Case item in c.Case1)
		{
			temp.AddRange(GetBundle(item, regisDetailId, todayTime));
		}
		return temp;
	}

	[AuthorizeUser(Type = "Admin")]
	private Case GetParent(Case c)
	{
		if (c.Case2 == null)
		{
			return c;
		}
		return GetParent(c.Case2);
	}

	[AuthorizeUser(Type = "Admin")]
	private int[] BundleCount(Case cas)
	{
		int[] count = new int[3];
		count[cas.CaseDifficultyId - 108]++;
		foreach (Case c in cas.Case1)
		{
			int[] result = BundleCount(c);
			for (int i = 0; i < 3; i++)
			{
				count[i] += result[i];
			}
		}
		return count;
	}

	[AuthorizeUser(Type = "Admin")]
	public Case GetParent(Case c, List<ExamCase> cases)
	{
		if (c.GroupId.HasValue && cases.Where((ExamCase x) => x.CaseId == c.GroupId).Count() <= 0)
		{
			return GetParent(c.Case2, cases);
		}
		return c;
	}

	[AuthorizeUser(Type = "Admin")]
	public ActionResult Edit()
	{
		if (base.Session[Key.CASE_SETTING_IDS] != null)
		{
			Dictionary<int, bool> ids = (Dictionary<int, bool>)base.Session[Key.CASE_SETTING_IDS];
			int id = ids.FirstOrDefault().Key;
			EditViewModel editViewModel = new EditViewModel();
			editViewModel.CaseSettings = caseSettingRepository.Get((CaseSetting t) => t.Id == id);
			editViewModel.Certifications = certificationRepository.Get();
			editViewModel.CaseTypes = caseTypeRepository.Get();
			editViewModel.CaseDifficulties = caseDifficultyRepository.Get();
			EditViewModel data = editViewModel;
			return View(data);
		}
		return RedirectToAction("Index");
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Admin")]
	public ActionResult Edit(CaseSetting data)
	{
		CaseSetting c = caseSettingRepository.Get((CaseSetting x) => x.CourseId == data.CourseId && x.Id != data.Id && x.ValidTo == null).LastOrDefault();
		if (c != null)
		{
			return ResponseJson("error", "Pengaturan soal untuk subjek ujian " + c.Course.Name.ToLower() + " sudah ada");
		}
		int error = 1;
		if (error < 0)
		{
			return ResponseJson("error", "Soal yang tersedia tidak mencukupi");
		}
		CaseSetting temp = caseSettingRepository.Find(data.Id);
		bool isChanged = false;
		CaseSetting copy = new CaseSetting();
		isChanged = isChanged || data.CourseId != temp.CourseId || data.PassingGrade != temp.PassingGrade || data.CaseSettingDetails.Count() != temp.CaseSettingDetails.Count();
		if (!isChanged)
		{
			for (int i = 0; i < data.CaseSettingDetails.Count(); i++)
			{
				CaseSettingDetail tempA = data.CaseSettingDetails.ElementAt(i);
				CaseSettingDetail tempB = temp.CaseSettingDetails.ElementAt(i);
				isChanged = isChanged || tempA.CaseTypeId != tempB.CaseTypeId || tempA.Duration != tempB.Duration || tempA.CaseSettingDetailDifficulties.Count() != tempB.CaseSettingDetailDifficulties.Count();
				if (!isChanged)
				{
					for (int j = 0; j < tempA.CaseSettingDetailDifficulties.Count(); j++)
					{
						CaseSettingDetailDifficulty tempAA = tempA.CaseSettingDetailDifficulties.ElementAt(j);
						CaseSettingDetailDifficulty tempBB = tempB.CaseSettingDetailDifficulties.ElementAt(j);
						isChanged = isChanged || tempAA.CaseCount != tempBB.CaseCount || tempAA.CaseDifficultyId != tempBB.CaseDifficultyId || tempAA.CaseTypeId != tempBB.CaseTypeId;
					}
				}
			}
		}
		if (isChanged)
		{
			temp.ValidTo = DateTime.Now;
			caseSettingRepository.Update(temp);
			data.Id = 0;
			caseSettingRepository.Add(data);
			DateTime now = DateTime.Now.Date;
			List<ExamSchedule> examSchedules = examScheduleRepository.Get((ExamSchedule x) => x.ExamDate >= now && x.CourseId == data.CourseId).ToList();
			foreach (ExamSchedule item in examSchedules)
			{
				int duration = data.CaseSettingDetails.Sum((CaseSettingDetail x) => x.Duration);
				item.EndTime = item.StartTime.Add(new TimeSpan(0, duration, 0));
				examScheduleRepository.Update(item);
			}
		}
		return ResponseJson("successAndRedirect", "Pengaturan soal telah diubah", base.Url.Action("Index"));
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Admin")]
	public ActionResult Delete(IndexViewModel data)
	{
		if (base.ModelState.IsValid && data.Ids.Where((KeyValuePair<int, bool> t) => t.Value).Count() > 0)
		{
			Dictionary<int, bool> ids = data.Ids.Where((KeyValuePair<int, bool> t) => t.Value).ToDictionary((KeyValuePair<int, bool> t) => t.Key, (KeyValuePair<int, bool> t) => t.Value);
			foreach (KeyValuePair<int, bool> item in ids)
			{
				CaseSetting cs = caseSettingRepository.Find(item.Key);
				cs.ValidTo = DateTime.Now;
				caseSettingRepository.Update(cs);
			}
		}
		return ResponseJson("successAndRedirect", "Pengaturan soal telah dihapus", base.Url.Action("Index"));
	}
}
