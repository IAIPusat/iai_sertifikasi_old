using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.Exercise;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using static IAICertification.Extensions.Enums;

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

        [AuthorizeUser (Type = "Member")]
        public ActionResult Detail(int? number = 0)
        {
            List<Case> cases = (List<Case>)Session[Key.EXERCISE_CASES];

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
            List<Case> cases = (List<Case>)Session[Key.EXERCISE_CASES];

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
            CaseSettingDetail caseSetting = caseSettingRepository.GetCaseSettingDetails(x => x.CaseSetting.CourseId == CourseId
                                                                && x.CaseTypeId == CaseTypeId && x.CaseSetting.ValidTo == null).FirstOrDefault();
            if (caseSetting == null)
                return ResponseJson("error", "Tidak ada soal latihan dengan spesifikasi yang dimasukan");

            List<Case> cases = new List<Case>();

            foreach (var item in caseSetting.CaseSettingDetailDifficulties.ToList())
            {
                for (int i = 0; i < item.CaseCount; i++)
                {
                    int approve = (int)CaseStatusDesc.Diterima;

                    List<Case> tempCases = caseRepository.Get(x => x.CaseMakerDetail.CaseMaking.CourseId == CourseId &&
                                                                x.CaseMakerDetail.CaseMaking.CaseTypeId == CaseTypeId &&
                                                                x.CaseDifficultyId == item.CaseDifficultyId &&
                                                                x.CaseReviews.Count() > 0)
                                                    .Where(x => x.CaseMakerDetail.CaseMaking.CaseRole.Name.ToLower() == "soal latihan")
                                                    .Where(x => x.CaseReviews.OrderBy(y => y.ReviewDate).LastOrDefault().Status == approve)
                                                    .Where(x => x.EfectiveStartDate.HasValue && x.EfectiveStartDate.Value <= DateTime.Now)
                                                    .Where(x => !x.EfectiveEndDate.HasValue || (x.EfectiveEndDate.HasValue && x.EfectiveEndDate >= DateTime.Now))
                                                    .Where(x => !x.ExpiredDate.HasValue || (x.ExpiredDate.HasValue && x.ExpiredDate >= DateTime.Now))
                                                    .Where(x => cases.Where(y => y.Id == x.Id).Count() <= 0)
                                                    .ToList();
                    if (tempCases.Count() <= 0)
                        return ResponseJson("error", "Tidak ada soal latihan dengan spesifikasi yang dimasukan");

                    Case c = tempCases.ElementAt((new Random()).Next(tempCases.Count()));
                    cases.Add(c);
                }
            }

            Session[Key.EXERCISE_CASES] = cases;

            return ResponseJson("redirect", Url.Action("Detail"));
        }
    }
}