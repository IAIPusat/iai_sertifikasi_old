using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.Exercise;

namespace IAICertification.Controllers
{

	public class ExerciseController : BaseController
	{
		private CertificationRepository certificationRepository;

		private CaseTypeRepository caseTypeRepository;

		private CaseRepository caseRepository;

		private CaseSettingRepository caseSettingRepository;

		public ExerciseController()
		{
			certificationRepository = CertificationRepository.GetInstance();
			caseTypeRepository = CaseTypeRepository.GetInstance();
			caseRepository = CaseRepository.GetInstance();
			caseSettingRepository = CaseSettingRepository.GetInstance();
		}

		[AuthorizeUser(Type = "Member")]
		public ActionResult Detail(int? number = 0)
		{
			List<Case> cases = (List<Case>)base.Session[Key.EXERCISE_CASES];
			DetailViewModel data = new DetailViewModel
			{
				Cases = cases
			};
			return View(data);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Member")]
		public ActionResult Detail(Dictionary<int, string> answers)
		{
			List<Case> cases = (List<Case>)base.Session[Key.EXERCISE_CASES];
			DetailViewModel data = new DetailViewModel
			{
				Cases = cases,
				Answers = answers
			};
			return View(data);
		}

		[AuthorizeUser(Type = "Member")]
		public ActionResult Index()
		{
			IndexViewModel data = new IndexViewModel
			{
				Certifications = certificationRepository.GetActive(),
				CaseTypes = caseTypeRepository.Get()
			};
			return View(data);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Member")]
		public ActionResult Index(int CourseId, int CaseTypeId)
		{
			CaseSettingDetail caseSetting = caseSettingRepository.GetCaseSettingDetails((CaseSettingDetail x) => x.CaseSetting.CourseId == CourseId && x.CaseTypeId == CaseTypeId && x.CaseSetting.ValidTo == null).FirstOrDefault();
			if (caseSetting == null)
			{
				return ResponseJson("error", "Tidak ada soal latihan dengan spesifikasi yang dimasukan");
			}
			List<Case> cases = new List<Case>();
			CaseSettingDetailDifficulty item;
			foreach (CaseSettingDetailDifficulty item2 in caseSetting.CaseSettingDetailDifficulties.ToList())
			{
				item = item2;
				int i = 0;
				while (true)
				{
					if (i >= item.CaseCount)
					{
						break;
					}
					int approve = 1;
					List<Case> tempCases = (from x in caseRepository.Get((Case x) => x.CaseMakerDetail.CaseMaking.CourseId == CourseId && x.CaseMakerDetail.CaseMaking.CaseTypeId == CaseTypeId && x.CaseDifficultyId == item.CaseDifficultyId && x.CaseReviews.Count() > 0)
											where x.CaseMakerDetail.CaseMaking.CaseRole.Name.ToLower() == "soal latihan"
											where x.CaseReviews.OrderBy((CaseReview y) => y.ReviewDate).LastOrDefault().Status == approve
											where x.EfectiveStartDate.HasValue && x.EfectiveStartDate.Value <= DateTime.Now
											where !x.EfectiveEndDate.HasValue || (x.EfectiveEndDate.HasValue && x.EfectiveEndDate >= DateTime.Now)
											where !x.ExpiredDate.HasValue || (x.ExpiredDate.HasValue && x.ExpiredDate >= DateTime.Now)
											where cases.Where((Case y) => y.Id == x.Id).Count() <= 0
											select x).ToList();
					if (tempCases.Count() <= 0)
					{
						return ResponseJson("error", "Tidak ada soal latihan dengan spesifikasi yang dimasukan");
					}
					Case c = tempCases.ElementAt(new Random().Next(tempCases.Count()));
					cases.Add(c);
					i++;
				}
			}
			base.Session[Key.EXERCISE_CASES] = cases;
			return ResponseJson("redirect", base.Url.Action("Detail"));
		}
	}
}