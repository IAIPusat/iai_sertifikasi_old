using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.CaseSetting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using static IAICertification.Extensions.Enums;

namespace IAICertification.Controllers
{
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
            if (ModelState.IsValid)
            {
                if (data.Ids.Where(t => t.Value).Count() > 0)
                {
                    Session[Key.CASE_SETTING_IDS] = data.Ids.Where(t => t.Value)
                                        .ToDictionary(t => t.Key, t => t.Value);
                    return ResponseJson("redirect", Url.Action("Edit"));
                }
            };

            return ResponseJson("redirect", Url.Action("Index"));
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
            CaseSetting c = caseSettingRepository.Get(x => x.CourseId == data.CourseId && x.ValidTo == null).LastOrDefault();

            if (c != null)
            {
                return ResponseJson("error", "Pengaturan soal untuk subjek ujian " + c.Course.Name.ToLower() + " sudah ada");
            }

            //caseSettingRepository.Add(data);
            int error = GenerateExamCaseNew(data);

            if (error < 0)
            {
                return ResponseJson("error", "Soal yang tersedia tidak mencukupi");
            }
            else
            {
                caseSettingRepository.Add(data);

                DateTime now = DateTime.Now.Date;

                List<ExamSchedule> examSchedules = examScheduleRepository.Get(x => x.ExamDate >= now && x.CourseId == data.CourseId).ToList();
                foreach (var item in examSchedules)
                {
                    int duration = data.CaseSettingDetails
                        .Sum(x => x.Duration);

                    item.EndTime = item.StartTime.Add(new TimeSpan(0, duration, 0));
                    examScheduleRepository.Update(item);
                }

                return ResponseJson("successAndRedirect", "Pengaturan soal telah disimpan", Url.Action("Index"));
            }
        }

        [AuthorizeUser(Type = "Admin")]
        public int GenerateExamCase(CaseSetting data)
        {
            List<ExamCase> caseToAdd = new List<ExamCase>();

            DateTime today = DateTime.Now.Date;
            DateTime todayTime = DateTime.Now;

            List<ExamSchedule> examschedules = examScheduleRepository
                .Get(x => x.CourseId == data.CourseId && x.ExamDate > today)
                .ToList();

            List<ExamCase> removed = examCaseRepository.Get(x => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.CourseId == data.CourseId
                                        && x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.ExamDate > today).ToList();
            examCaseRepository.Delete(removed);
            
            //foreach (var item in examschedules)
            //{
            //    int id = item.Id;
            //    foreach (var item3 in examCaseRepository.Get(x => x.ExamScheduleId == id).ToList())
            //    {
            //        examCaseRepository.Delete(examCaseRepository.Find(item3.Id));
            //    }
            //}

            Random rand = new Random();

            int approve = (int)CaseStatusDesc.Diterima;
            List<Case> cases = caseRepository.Get(x => x.CaseMakerDetail.CaseMaking.CourseId == data.CourseId
                                                && x.CaseReviews.Count() > 0
                                                && x.CaseMakerDetail.CaseMaking.CaseRole.Name.ToLower() == "soal ujian")
                                            .Where(x => x.CaseReviews.OrderBy(y => y.ReviewDate).LastOrDefault().Status == approve)
                                            .Where(x => x.EfectiveStartDate.HasValue && x.EfectiveStartDate.Value <= DateTime.Now.Date)
                                            .Where(x => !x.EfectiveEndDate.HasValue || (x.EfectiveEndDate.HasValue && x.EfectiveEndDate >= DateTime.Now.Date))
                                            .Where(x => !x.ExpiredDate.HasValue || (x.ExpiredDate.HasValue && x.ExpiredDate >= DateTime.Now.Date))
                                            .Where(x => x.ExamCases.Select(y => y.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule).Distinct().Count() < (x.Duration ?? 0))
                                            .ToList();

            foreach (var i in examschedules.ToList())
            {
                foreach (var j in i.ExamScheduleLocations.SelectMany(x => x.ExamScheduleRegistrationDetails).ToList())
                {
                    List<Case> tempCases = new List<Case>(cases);

                    foreach (var k in data.CaseSettingDetails.ToList())
                    {
                        foreach (var l in k.CaseSettingDetailDifficulties.ToList())
                        {
                            for (int m = 0; m < l.CaseCount; m++)
                            {
                                List<Case> temp = tempCases.Where(x => x.CaseMakerDetail.CaseMaking.CaseTypeId == k.CaseTypeId
                                                            && x.CaseDifficultyId == l.CaseDifficultyId).ToList();

                                int count = temp.Select(x => x.SyllabusSubMaterial.Syllabu).Distinct().Count();
                                if (count <= 0) return -1;

                                Syllabu syllabus = temp.Select(x => x.SyllabusSubMaterial.Syllabu).Distinct().OrderBy(x => x.Id).ElementAt(m % count);

                                count = temp.Select(x => x.SyllabusSubMaterial).Where(x => x.SyllabusId == syllabus.Id).Distinct().Count();
                                if (count <= 0) return -1;

                                int syllabus_idx = rand.Next(count);
                                int subMaterialId = temp.Select(x => x.SyllabusSubMaterial).Where(x => x.SyllabusId == syllabus.Id).Distinct().ElementAt(syllabus_idx).Id;

                                List<Case> specCase = temp.Where(x => x.SyllabusSubMaterialId == subMaterialId).ToList();

                                if (specCase.Count <= 0) return -1;

                                int idx = rand.Next(specCase.Count);
                                Case c = specCase.ElementAt(idx);
                                //c = GetParent(c, caseToAdd);

                                //caseToAdd.Add(new ExamCase
                                //{
                                //    CaseId = c.Id,
                                //    ExamScheduleRegistrationDetailId = j.Id,
                                //    GeneratedAt = todayTime
                                //});

                                //tempCases.Remove(c);

                                while(m < l.CaseCount && c != GetParent(c, caseToAdd))
                                {
                                    c = GetParent(c, caseToAdd);

                                    caseToAdd.Add(new ExamCase
                                    {
                                        CaseId = c.Id,
                                        ExamScheduleRegistrationDetailId = j.Id,
                                        GeneratedAt = todayTime
                                    });

                                    tempCases.Remove(c);

                                    m++;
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

            //foreach (var item in examschedules)
            //{


            //    foreach (var item1 in data.CaseSettingDetails.ToList())
            //    {
            //        foreach (var it in item1.CaseSettingDetailDifficulties.ToList())
            //        {
            //            for (int i = 0; i < it.CaseCount; i++)
            //            {
            //                int approve = (int)CaseStatusDesc.Diterima;

            //                List<Case> tempCases = caseRepository.Get(x => x.CaseMakerDetail.CaseMaking.CourseId == item.CourseId &&
            //                                                            x.CaseMakerDetail.CaseMaking.CaseTypeId == item1.CaseTypeId &&
            //                                                            x.CaseDifficultyId == it.CaseDifficultyId &&
            //                                                            x.CaseReviews.Count() > 0)
            //                                        .Where(x => x.CaseMakerDetail.CaseMaking.CaseRole.Name.ToLower() == "soal ujian")
            //                                        .Where(x => x.CaseReviews.OrderBy(y => y.ReviewDate).LastOrDefault().Status == approve)
            //                                        .Where(x => x.EfectiveStartDate.HasValue && x.EfectiveStartDate.Value <= DateTime.Now.Date)
            //                                        .Where(x => !x.EfectiveEndDate.HasValue || (x.EfectiveEndDate.HasValue && x.EfectiveEndDate >= DateTime.Now.Date))
            //                                        .Where(x => !x.ExpiredDate.HasValue || (x.ExpiredDate.HasValue && x.ExpiredDate >= DateTime.Now.Date))
            //                                        .Where(x => cases.Where(y => y.Id == x.Id).Count() <= 0).ToList();

            //                if (tempCases.Count() <= 0) return -1;

            //                Case c = tempCases.ElementAt((new Random()).Next(tempCases.Count()));

            //                ExamCase examCase = new ExamCase
            //                {
            //                    ExamScheduleId = item.Id,
            //                    CaseId = c.Id
            //                };
            //                examCaseRepository.Add(examCase);

            //                cases.Add(c);
            //            }
            //        }
            //    }
            //}

            todayTime = DateTime.Now;
            foreach (var item in caseToAdd)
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

            List<ExamSchedule> examschedules = examScheduleRepository
                .Get(x => x.CourseId == data.CourseId && x.ExamDate > today)
                .ToList();

            List<ExamCase> removed = examCaseRepository.Get(x => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.CourseId == data.CourseId
                                        && x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.ExamDate > today).ToList();
            examCaseRepository.Delete(removed);

            Random rand = new Random();

            int approve = (int)CaseStatusDesc.Diterima;
            List<Case> cases = caseRepository.Get(x => x.CaseMakerDetail.CaseMaking.CourseId == data.CourseId
                                                && x.CaseReviews.Count() > 0
                                                && x.CaseMakerDetail.CaseMaking.CaseRole.Name.ToLower() == "soal ujian")
                                            .Where(x => x.CaseReviews.OrderBy(y => y.ReviewDate).LastOrDefault().Status == approve)
                                            .Where(x => x.EfectiveStartDate.HasValue && x.EfectiveStartDate.Value <= DateTime.Now.Date)
                                            .Where(x => !x.EfectiveEndDate.HasValue || (x.EfectiveEndDate.HasValue && x.EfectiveEndDate >= DateTime.Now.Date))
                                            .Where(x => !x.ExpiredDate.HasValue || (x.ExpiredDate.HasValue && x.ExpiredDate >= DateTime.Now.Date))
                                            .Where(x => x.ExamCases.Select(y => y.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule).Distinct().Count() < (x.Duration ?? 0))
                                            .ToList();

            foreach (var i in examschedules.ToList())
            {
                foreach (var j in i.ExamScheduleLocations.SelectMany(x => x.ExamScheduleRegistrationDetails).ToList())
                {
                    List<ExamCase> caseToAdd = new List<ExamCase>();
                    List<Case> tempCases = new List<Case>(cases);

                    int length = data.CaseSettingDetails.Count();
                    for (int ki = 0; ki < length; ki++)
                    {
                        CaseSettingDetail k = data.CaseSettingDetails.ElementAt(ki);
                        int caseNeedCount = k.CaseSettingDetailDifficulties.Sum(x => x.CaseCount);

                        for (int m = 0; m < caseNeedCount; m++)
                        {
                            List<Case> temp = tempCases
                                .Where(x => x.CaseMakerDetail.CaseMaking.CaseTypeId == k.CaseTypeId).ToList();

                            int count = temp.Select(x => x.SyllabusSubMaterial.Syllabu).Distinct().Count();
                            if (count <= 0) return -1;

                            Syllabu syllabus = temp.Select(x => x.SyllabusSubMaterial.Syllabu).Distinct().OrderBy(x => x.Id).ElementAt(m % count);

                            count = temp.Select(x => x.SyllabusSubMaterial).Where(x => x.SyllabusId == syllabus.Id).Distinct().Count();
                            if (count <= 0) return -1;

                            int syllabus_idx = rand.Next(count);
                            int subMaterialId = temp.Select(x => x.SyllabusSubMaterial).Where(x => x.SyllabusId == syllabus.Id).Distinct().ElementAt(syllabus_idx).Id;

                            List<Case> specCase = temp.Where(x => x.SyllabusSubMaterialId == subMaterialId).ToList();
                            if (specCase.Count <= 0) return -1;

                            specCase = specCase
                                    .Select(x => GetParent(x))
                                    .Distinct().ToList();

                            List<Case> tempSpecCase = specCase
                                    .Select(x => new
                                    {
                                        Case = x,
                                        Counts = BundleCount(x),
                                    })
                                    .Where(x =>
                                        x.Counts[0] <= Needs(k, 108, caseToAdd)
                                        && x.Counts[1] <= Needs(k, 109, caseToAdd)
                                        && x.Counts[2] <= Needs(k, 110, caseToAdd)
                                    )
                                    .Select(x => x.Case).ToList();

                            bool suitable = false;
                            if (tempSpecCase.Count() > 0)
                            {
                                specCase = tempSpecCase;
                                suitable = true;
                            }

                            int idx = rand.Next(specCase.Count);
                            Case c = specCase.ElementAt(idx);

                            if (suitable)
                            {
                                caseToAdd.AddRange(GetBundle(c, j.Id, todayTime));
                            }
                            else
                            {
                                List<ExamCase> tempCaseToAdd = caseToAdd
                                        .Select(x => new
                                        {
                                            ExamCase = x,
                                            Case = caseRepository.Find(x.CaseId)
                                        })
                                    .Where(x => GetParent(x.Case).Case1 != null && GetParent(x.Case).Case1.Count() > 0)
                                    .Select(x => x.ExamCase)
                                    .ToList();

                                tempSpecCase = specCase
                                        .Select(x => new
                                        {
                                            Case = x,
                                            Counts = BundleCount(x),
                                        })
                                        .Where(x =>
                                            x.Counts[0] <= Needs(k, 108, tempCaseToAdd)
                                            && x.Counts[1] <= Needs(k, 109, tempCaseToAdd)
                                            && x.Counts[2] <= Needs(k, 110, tempCaseToAdd)
                                        )
                                        .Select(x => x.Case).ToList();

                                suitable = false;
                                if (tempSpecCase.Count() > 0)
                                {
                                    specCase = tempSpecCase;
                                    suitable = true;
                                }

                                idx = rand.Next(specCase.Count);
                                c = specCase.ElementAt(idx);

                                if (suitable)
                                {
                                    caseToAdd.AddRange(GetBundle(c, j.Id, todayTime));

                                    int easy = Over(k, 108, caseToAdd);
                                    List<ExamCase> removeCase = caseToAdd
                                        .Select(x => new
                                        {
                                            ExamCase = x,
                                            Case = caseRepository.Find(x.CaseId)
                                        })
                                        .Where(x => GetParent(x.Case).Case1 == null || GetParent(x.Case).Case1.Count() <= 0)
                                        .Where(x => x.Case.CaseDifficultyId == 108)
                                        .Select(x => x.ExamCase)
                                        .Take(easy)
                                        .ToList();

                                    foreach (var item in removeCase)
                                    {
                                        caseToAdd.Remove(item);
                                        tempCases.Add(caseRepository.Find(item.CaseId));
                                    }

                                    int medium = Over(k, 109, caseToAdd);
                                    removeCase = caseToAdd
                                        .Select(x => new
                                        {
                                            ExamCase = x,
                                            Case = caseRepository.Find(x.CaseId)
                                        })
                                        .Where(x => GetParent(x.Case).Case1 == null || GetParent(x.Case).Case1.Count() <= 0)
                                        .Where(x => x.Case.CaseDifficultyId == 109)
                                        .Select(x => x.ExamCase)
                                        .Take(medium)
                                        .ToList();

                                    foreach (var item in removeCase)
                                    {
                                        caseToAdd.Remove(item);
                                        tempCases.Add(caseRepository.Find(item.CaseId));
                                    }

                                    int hard = Over(k, 110, caseToAdd);
                                    removeCase = caseToAdd
                                        .Select(x => new
                                        {
                                            ExamCase = x,
                                            Case = caseRepository.Find(x.CaseId)
                                        })
                                        .Where(x => GetParent(x.Case).Case1 == null || GetParent(x.Case).Case1.Count() <= 0)
                                        .Where(x => x.Case.CaseDifficultyId == 110)
                                        .Select(x => x.ExamCase)
                                        .Take(hard)
                                        .ToList();

                                    foreach (var item in removeCase)
                                    {
                                        caseToAdd.Remove(item);
                                        tempCases.Add(caseRepository.Find(item.CaseId));
                                    }
                                }
                                else
                                {
                                    List<ExamCase> all = GetBundle(c, j.Id, todayTime);
                                    List<ExamCase> easy = all.Where(x => x.Case.CaseDifficultyId == 108).Take(Needs(k, 108, caseToAdd)).ToList();
                                    List<ExamCase> medium = all.Where(x => x.Case.CaseDifficultyId == 109).Take(Needs(k, 109, caseToAdd)).ToList();
                                    List<ExamCase> hard = all.Where(x => x.Case.CaseDifficultyId == 110).Take(Needs(k, 110, caseToAdd)).ToList();

                                    caseToAdd.AddRange(easy);
                                    caseToAdd.AddRange(medium);
                                    caseToAdd.AddRange(hard);
                                }
                            }

                            m = caseToAdd.Where(x => caseRepository.Find(x.CaseId).CaseMakerDetail.CaseMaking.CaseTypeId == k.CaseTypeId).Count();
                            m--;

                            foreach (var item in caseToAdd)
                            {
                                Case cRemove = tempCases.Where(x => x.Id == item.CaseId).FirstOrDefault();
                                if (cRemove != null)
                                    tempCases.Remove(cRemove);
                            }
                        }
                    }
                    caseAll.AddRange(caseToAdd);
                }
            }

            todayTime = DateTime.Now;
            foreach (var item in caseAll)
            {
                item.GeneratedAt = todayTime;
            }

            examCaseRepository.Add(caseAll);

            return 0;
        }

        [AuthorizeUser(Type = "Admin")]
        private int Over(CaseSettingDetail detail, int difficultyId, List<ExamCase> caseToAdd)
        {
            CaseSettingDetailDifficulty temp = detail.CaseSettingDetailDifficulties.Where(y => y.CaseDifficultyId == difficultyId).FirstOrDefault();
            int needs = temp == null ? 0 : temp.CaseCount;
            int exists = caseToAdd.Where(x => caseRepository.Find(x.CaseId).CaseDifficultyId == difficultyId).Count();

            return exists - needs < 0 ? 0 : exists - needs;
        }

        [AuthorizeUser(Type = "Admin")]
        private int Needs(CaseSettingDetail detail, int difficultyId, List<ExamCase> caseToAdd)
        {
            CaseSettingDetailDifficulty temp = detail.CaseSettingDetailDifficulties.Where(y => y.CaseDifficultyId == difficultyId).FirstOrDefault();
            int needs = temp == null ? 0 : temp.CaseCount;
            int exists = caseToAdd.Where(x => caseRepository.Find(x.CaseId).CaseDifficultyId == difficultyId).Count();

            return needs - exists < 0 ? 0 : needs - exists;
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

            foreach (var item in c.Case1)
            {
                temp.AddRange(GetBundle(item, regisDetailId, todayTime));
            }

            return temp;
        }

        [AuthorizeUser(Type = "Admin")]
        private Case GetParent(Case c)
        {
            if (c.Case2 == null)
                return c;

            return GetParent(c.Case2);
        }

        [AuthorizeUser(Type = "Admin")]
        private int[] BundleCount(Case cas)
        {
            int[] count = new int[] { 0, 0, 0 };
            count[cas.CaseDifficultyId - 108] += 1;

            foreach (var c in cas.Case1)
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
            if (c.GroupId != null && cases.Where(x => x.CaseId == c.GroupId).Count() <= 0)
                return GetParent(c.Case2, cases);
            else
                return c;
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult Edit()
        {
            if (Session[Key.CASE_SETTING_IDS] != null)
            {
                Dictionary<int, bool> ids = (Dictionary<int, bool>)Session[Key.CASE_SETTING_IDS];

                int id = ids.FirstOrDefault().Key;

                EditViewModel data = new EditViewModel()
                {
                    CaseSettings = caseSettingRepository.Get(t => t.Id == id),
                    Certifications = certificationRepository.Get(),
                    CaseTypes = caseTypeRepository.Get(),
                    CaseDifficulties = caseDifficultyRepository.Get()
                };

                return View(data);
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Edit(CaseSetting data)
        {
            CaseSetting c = caseSettingRepository.Get(x => x.CourseId == data.CourseId && x.Id != data.Id && x.ValidTo == null).LastOrDefault();

            if (c != null)
            {
                return ResponseJson("error", "Pengaturan soal untuk subjek ujian " + c.Course.Name.ToLower() + " sudah ada");
            }

            int error = GenerateExamCase(data);

            if (error < 0)
            {
                return ResponseJson("error", "Soal yang tersedia tidak mencukupi");
            }
            else
            {
                CaseSetting temp = caseSettingRepository.Find(data.Id);

                bool isChanged = false;

                CaseSetting copy = new CaseSetting();
                isChanged = isChanged || data.CourseId != temp.CourseId;
                isChanged = isChanged || data.PassingGrade != temp.PassingGrade;
                isChanged = isChanged || data.CaseSettingDetails.Count() != temp.CaseSettingDetails.Count();
                if (isChanged == false) {
                    for (int i = 0; i < data.CaseSettingDetails.Count(); i++)
                    {
                        CaseSettingDetail tempA = data.CaseSettingDetails.ElementAt(i);
                        CaseSettingDetail tempB = temp.CaseSettingDetails.ElementAt(i);

                        isChanged = isChanged || tempA.CaseTypeId != tempB.CaseTypeId;
                        isChanged = isChanged || tempA.Duration != tempB.Duration;
                        isChanged = isChanged || tempA.CaseSettingDetailDifficulties.Count() != tempB.CaseSettingDetailDifficulties.Count();

                        if (isChanged == false)
                        {
                            for (int j = 0; j < tempA.CaseSettingDetailDifficulties.Count(); j++)
                            {
                                CaseSettingDetailDifficulty tempAA = tempA.CaseSettingDetailDifficulties.ElementAt(j);
                                CaseSettingDetailDifficulty tempBB = tempB.CaseSettingDetailDifficulties.ElementAt(j);

                                isChanged = isChanged || tempAA.CaseCount != tempBB.CaseCount;
                                isChanged = isChanged || tempAA.CaseDifficultyId != tempBB.CaseDifficultyId;
                                isChanged = isChanged || tempAA.CaseTypeId != tempBB.CaseTypeId;
                            }
                        }
                    }
                }
                
                if (isChanged)
                {
                    //temp.CourseId = data.CourseId;
                    //temp.PassingGrade = data.PassingGrade;

                    //foreach (var item in temp.CaseSettingDetails.ToList())
                    //{
                    //    if (data.CaseSettingDetails.Where(x => x.CaseTypeId == item.CaseTypeId).Count() <= 0)
                    //    {
                    //        foreach (var it in item.CaseSettingDetailDifficulties.ToList())
                    //        {
                    //            caseSettingRepository.RemoveCaseSettingDetailDifficulties(it);
                    //        }

                    //        caseSettingRepository.RemoveCaseSettingDetails(item);
                    //    }
                    //    else
                    //    {
                    //        CaseSettingDetail test = data.CaseSettingDetails.Where(x => x.CaseTypeId == item.CaseTypeId).FirstOrDefault();
                    //        item.Duration = test.Duration;

                    //        foreach (var it in item.CaseSettingDetailDifficulties.ToList())
                    //        {
                    //            if (test.CaseSettingDetailDifficulties.Where(x => x.CaseDifficultyId == it.CaseDifficultyId).Count() <= 0)
                    //            {
                    //                caseSettingRepository.RemoveCaseSettingDetailDifficulties(it);
                    //            }
                    //            else
                    //            {
                    //                it.CaseCount = test.CaseSettingDetailDifficulties.Where(x => x.CaseDifficultyId == it.CaseDifficultyId).FirstOrDefault().CaseCount;
                    //            }
                    //        }

                    //        foreach (var it in test.CaseSettingDetailDifficulties.ToList())
                    //        {
                    //            if (item.CaseSettingDetailDifficulties.Where(x => x.CaseDifficultyId == it.CaseDifficultyId).Count() <= 0)
                    //            {
                    //                item.CaseSettingDetailDifficulties.Add(it);
                    //            }
                    //        }
                    //    }
                    //}

                    //foreach (var item in data.CaseSettingDetails.ToList())
                    //{
                    //    if (temp.CaseSettingDetails.Where(x => x.CaseTypeId == item.CaseTypeId).Count() <= 0)
                    //    {
                    //        temp.CaseSettingDetails.Add(item);
                    //    }
                    //}

                    temp.ValidTo = DateTime.Now;
                    caseSettingRepository.Update(temp);

                    data.Id = 0;
                    caseSettingRepository.Add(data);

                    DateTime now = DateTime.Now.Date;

                    List<ExamSchedule> examSchedules = examScheduleRepository.Get(x => x.ExamDate >= now && x.CourseId == data.CourseId).ToList();
                    foreach (var item in examSchedules)
                    {
                        int duration = data.CaseSettingDetails
                            .Sum(x => x.Duration);

                        item.EndTime = item.StartTime.Add(new TimeSpan(0, duration, 0));
                        examScheduleRepository.Update(item);
                    }
                }

                return ResponseJson("successAndRedirect", "Pengaturan soal telah diubah", Url.Action("Index"));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Delete(IndexViewModel data)
        {
            if (ModelState.IsValid)
            {
                if (data.Ids.Where(t => t.Value).Count() > 0)
                {
                    Dictionary<int, bool> ids =
                        data.Ids.Where(t => t.Value)
                            .ToDictionary(t => t.Key, t => t.Value);

                    foreach (var item in ids)
                    {
                        CaseSetting cs = caseSettingRepository.Find(item.Key);

                        cs.ValidTo = DateTime.Now;

                        caseSettingRepository.Update(cs);

                        //foreach (var csd in cs.CaseSettingDetails.ToList())
                        //{
                        //    foreach (var csdf in csd.CaseSettingDetailDifficulties.ToList())
                        //    {
                        //        caseSettingRepository.RemoveCaseSettingDetailDifficulties(csdf);
                        //    }
                        //    caseSettingRepository.RemoveCaseSettingDetails(csd);
                        //}
                        //caseSettingRepository.Delete(cs);
                    }
                }
            };

            return ResponseJson("successAndRedirect", "Pengaturan soal telah dihapus", Url.Action("Index"));
        }
    }
}