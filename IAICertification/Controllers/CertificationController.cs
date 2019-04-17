using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.Certification;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace IAICertification.Controllers
{
    public class CertificationController : BaseController
    {
        private CertificationRepository certificationRepository;
        private CourseRepository courseRepository;
        private DocumentTypeRepository documentTypeRepository;
        private MembershipTypeRepository membershipTypeRepository;
        private ExamScheduleRegistrationRepository examScheduleRegistrationRepository;
        private ExamCaseRepository examCaseRepository;
        private ExamScoreRepository examScoreRepository;
        private CaseSettingRepository caseSettingRepository;
        private ExamScheduleRepository examScheduleRepository;
        private ExamCorrectorRepository examCorrectorRepository;
        private ExamResultRepository examResultRepository;

        public CertificationController()
        {
            certificationRepository = CertificationRepository.GetInstance();
            courseRepository = CourseRepository.GetInstance();
            documentTypeRepository = DocumentTypeRepository.GetInstance();
            membershipTypeRepository = MembershipTypeRepository.GetInstance();
            examScheduleRegistrationRepository = ExamScheduleRegistrationRepository.GetInstance();
            examCaseRepository = ExamCaseRepository.GetInstance();
            examScoreRepository = ExamScoreRepository.GetInstance();
            caseSettingRepository = CaseSettingRepository.GetInstance();
            examScheduleRepository = ExamScheduleRepository.GetInstance();
            examCorrectorRepository = ExamCorrectorRepository.GetInstance();
            examResultRepository = ExamResultRepository.GetInstance();
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult Index(bool WithTrash = false)
        {
            IndexViewModel data = new IndexViewModel()
            {
                Certifications = WithTrash ?
                                    certificationRepository.Get() :
                                    certificationRepository.GetActive(),
                WithTrash = WithTrash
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
                    Session[Key.CERTIFICATION_IDS] = data.Ids.Where(t => t.Value)
                                        .ToDictionary(t => t.Key, t => t.Value);
                    return ResponseJson("redirect", Url.Action("Edit"));
                }
            };

            return ResponseJson("redirect", Url.Action("Index"));
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult Create()
        {
            Session["TEMP_PHOTO"] = null;

            CreateViewModel data = new CreateViewModel()
            {
                AllDocumentTypes = documentTypeRepository.Get(),
                AllMembershipTypes = membershipTypeRepository.Get()
            };

            return View(data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Create(CreateViewModel data)
        {
            data.Certification.DocumentTypes = data.Certification.DocumentTypes ?? new List<DocumentType>();
            data.Certification.DocumentTypes = documentTypeRepository.Get(data.Certification.DocumentTypes.Select(x => x.Id).ToList());
            data.Certification.Image = Session["TEMP_PHOTO"] == null || Session["TEMP_PHOTO"].ToString() == "" ? null : Session["TEMP_PHOTO"].ToString();

            certificationRepository.Add(data.Certification);
            return ResponseJson("successAndRedirect", "Sertifikasi telah disimpan", Url.Action("Index"));
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult Edit()
        {
            Session["TEMP_PHOTO"] = null;

            if (Session[Key.CERTIFICATION_IDS] != null)
            {
                Dictionary<int, bool> ids = (Dictionary<int, bool>)Session[Key.CERTIFICATION_IDS];
                EditViewModel data = new EditViewModel()
                {
                    SelectedCertifications = certificationRepository.Get(ids.Select(x => x.Key).ToList()),
                    AllDocumentTypes = documentTypeRepository.Get(),
                    AllMembershipTypes = membershipTypeRepository.Get()
                };

                return View(data);
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Edit(EditViewModel data)
        {
            Certification certification = certificationRepository.Find(data.Certification.Id);
            certification.Agreement = data.Certification.Agreement;
            certification.Code = data.Certification.Code;
            certification.Description = data.Certification.Description;
            certification.Duration = data.Certification.Duration;
            certification.Name = data.Certification.Name;
            certification.Requirement = data.Certification.Requirement;
            certification.Rule = data.Certification.Rule;
            certification.ValidFrom = data.Certification.ValidFrom;
            certification.ValidTo = data.Certification.ValidTo;
            certification.CertificateTemplate = data.Certification.CertificateTemplate;
            certification.Image = Session["TEMP_PHOTO"] == null || Session["TEMP_PHOTO"].ToString() == "" ? certification.Image : Session["TEMP_PHOTO"].ToString();

            foreach (var item in certification.Courses.ToList())
            {
                if (data.Certification.Courses.Where(x => x.Id == item.Id).Count() <= 0)
                {
                    courseRepository.RemoveHistory(item);
                    courseRepository.Delete(item);
                }
                else
                {
                    Course c = data.Certification.Courses.Where(x => x.Id == item.Id).FirstOrDefault();
                    item.Name = c.Name;
                    item.Description = c.Description;

                    if (item.CourseHistories.LastOrDefault().CorrectorCount != c.CourseHistories.LastOrDefault().CorrectorCount)
                    {
                        item.CourseHistories.LastOrDefault().ValidTo = DateTime.Now;
                        item.CourseHistories.Add(new CourseHistory
                        {
                            CorrectorCount = c.CourseHistories.LastOrDefault().CorrectorCount,
                        });
                    }
                }
            }

            foreach (var item in data.Certification.Courses.ToList())
            {
                if (item.Id == 0)
                {
                    certification.Courses.Add(item);
                }
            }

            foreach (var item in certification.CertificationMembershipTypes.ToList())
            {
                if (data.Certification.CertificationMembershipTypes.Where(x => x.MembershipTypeId == item.MembershipTypeId).Count() <= 0)
                {
                    certificationRepository.RemoveMembershipType(item);
                }
                else
                {
                    item.Packet = data.Certification.CertificationMembershipTypes.Where(x => x.MembershipTypeId == item.MembershipTypeId).FirstOrDefault().Packet;
                }
            }

            foreach (var item in data.Certification.CertificationMembershipTypes.ToList())
            {
                if (certification.CertificationMembershipTypes.Where(x => x.MembershipTypeId == item.MembershipTypeId).Count() <= 0)
                {
                    certification.CertificationMembershipTypes.Add(item);
                }
            }

            data.Certification.DocumentTypes = data.Certification.DocumentTypes ?? new List<DocumentType>();
            foreach (var item in certification.DocumentTypes.ToList())
            {
                if (data.Certification.DocumentTypes.Where(x => x.Id == item.Id).Count() <= 0)
                {
                    certification.DocumentTypes.Remove(item);
                }
            }

            foreach (var item in data.Certification.DocumentTypes.ToList())
            {
                if (certification.DocumentTypes.Where(x => x.Id == item.Id).Count() <= 0)
                {
                    DocumentType documentType = documentTypeRepository.Find(item.Id);
                    certification.DocumentTypes.Add(documentType);
                }
            }

            certificationRepository.Update(certification);
            return ResponseJson("successAndRedirect", "Sertifikasi telah diubah", Url.Action("Index"));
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
                        Certification certification = certificationRepository.Find(item.Key);
                        courseRepository.Delete(certification.Courses.ToList());
                        certificationRepository.RemoveMembershipTypes(certification.CertificationMembershipTypes);
                        certification.DocumentTypes.Clear();

                        certificationRepository.Delete(certification);
                    }
                }
            };

            return ResponseJson("successAndRedirect", "Sertifikasi telah dihapus", Url.Action("Index"));
        }

        [AuthorizeUser(Type = "Member")]
        public ActionResult Registered()
        {
            string memberId = ((Member)Session[Key.USER]).Id;
            int id = Session["Registered Certification"] == null ? -1 : (int)Session["Registered Certification"];

            RegisteredViewModel data = new RegisteredViewModel();
            data.Courses = examScheduleRegistrationRepository
                .GetRegistrationDetails(x => x.ExamScheduleRegistration.MemberId == memberId
                    && (id < 0 ? true : x.ExamScheduleLocation.ExamSchedule.Course.CertificationId == id)
                )
                .Where(x => IsPass(x.ExamScheduleLocation.ExamScheduleId, x.ExamScheduleRegistration.MemberId))
                .Where(x => x.ExamScheduleRegistration.Date >= x.ExamScheduleLocation.ExamSchedule.Course.Certification.CertificationMembers
                                .Where(y => y.MemberId == memberId).LastOrDefault().Date)
                .Select(x => x.ExamScheduleLocation.ExamSchedule.Course).Distinct().ToList();

            if (Session["Registered Certification"] != null)
            {
                TempData["CertificationId"] = id;
                Session["Registered Certification"] = null;
            }

            return View(data);
        }
        public int GetScore(int scheduleId, string memberId)
        {
            ExamResult examResult = examResultRepository.Get(x => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId
                && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId
            ).OrderBy(x => x.Id).LastOrDefault() ?? new ExamResult { TotalScore = 0 };

            return examResult.TotalScore;
            //Models.ExamSchedule examSchedule = examScheduleRepository.Find(scheduleId);
            //int maxScore = 0;

            //List<User> users = new List<User>();
            //users.Add(new User { Id = -1 });

            ////foreach (var i in (examSchedule.Users.ToList().Count() > 0 ? examSchedule.Users.ToList() : users.ToList()))
            //List<ExamCorrector> examCorrectors = examCorrectorRepository.Get(x => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId
            //    && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId
            //).ToList();

            //ExamCorrector temp = examCorrectors.LastOrDefault();

            //List<User> correctors = examCorrectors.Count() == examSchedule.Course
            //    .CourseHistories.Where(x => (x.ValidTo != null && temp != null && x.ValidTo > temp.GeneratedAt)
            //        || x.ValidTo == null).OrderBy(x => x.Id).FirstOrDefault().CorrectorCount ? examCorrectors.Select(x => x.User).Distinct().ToList() : new List<Models.User>();

            //foreach (var i in (correctors.Count() > 0 ? correctors : users.ToList()))
            //{
            //    int courseId = examScheduleRegistrationRepository.GetRegistrationDetails(x =>
            //        x.ExamScheduleLocation.ExamScheduleId == scheduleId).FirstOrDefault().ExamScheduleLocation.ExamSchedule.CourseId;

            //    ExamCase tempExamCase = examCaseRepository.Get(x => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId
            //        && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId
            //    ).FirstOrDefault();

            //    List<CaseSettingDetail> caseSettings = caseSettingRepository.Get(x => x.CourseId == courseId).Where(x =>
            //        (x.ValidTo != null && tempExamCase != null && x.ValidTo > tempExamCase.GeneratedAt) || x.ValidTo == null)
            //        .OrderBy(x => x.Id)
            //        .FirstOrDefault().CaseSettingDetails
            //        .ToList();

            //    float totalDuration = caseSettings.Sum(x => x.Duration);

            //    float score = 0;
            //    foreach (var it in caseSettings.Select(x => x.CaseType).Distinct().ToList())
            //    {
            //        float total = 0;

            //        List<ExamCase> examCases = examCaseRepository.Get(x =>
            //            x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId
            //            && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId
            //            && x.Case.CaseMakerDetail.CaseMaking.CaseTypeId == it.Id
            //        ).ToList();

            //        float duration = caseSettings.Where(x => x.CaseTypeId == it.Id)
            //            .FirstOrDefault().Duration;

            //        foreach (var item in examCases)
            //        {
            //            if (item.Case.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "pilihan ganda")
            //            {
            //                total += item.ExamAnswers.Where(x => x.MemberId == memberId).Count() <= 0 ? 0 : (item.Case.CaseChoiceId == item.ExamAnswers.Where(x => x.MemberId == memberId).LastOrDefault().AnswerChoiceId ? 100 : 0);
            //            }
            //            else if (i.Id > -1)
            //            {
            //                int id = item.Id;
            //                int userid = i.Id;
            //                if (examScoreRepository.Get(x => x.ExamCaseId == id && x.MemberId == memberId && x.CorrectorId == userid).Count() <= 0)
            //                {
            //                    return -1;
            //                }
            //                total += examScoreRepository.Get(x => x.MemberId == memberId && x.ExamCaseId == id && x.CorrectorId == userid).Count() <= 0 ? 0 :
            //                    examScoreRepository.Get(x => x.MemberId == memberId && x.ExamCaseId == id && x.CorrectorId == userid).OrderBy(x => x.Date).LastOrDefault().Score;
            //            }
            //        }
            //        score += ((total / (float)examCases.Count()) * (duration / totalDuration));
            //    }

            //    maxScore = maxScore < (int)Math.Ceiling(score) ? (int)Math.Ceiling(score) : maxScore;
            //}

            //return maxScore;
        }

        public bool IsPass(int scheduleId, string memberId)
        {
            Models.ExamResult examResult = examResultRepository.Get(x => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId
                && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId
            ).OrderBy(x => x.Id).LastOrDefault() ?? new Models.ExamResult { IsPass = 0 };

            return examResult.IsPass == 1 ? true : false;
            //int courseId = examScheduleRegistrationRepository.GetRegistrationDetails(x =>
            //    x.ExamScheduleLocation.ExamScheduleId == scheduleId).FirstOrDefault().ExamScheduleLocation.ExamSchedule.CourseId;

            //ExamCase tempExamCase = examCaseRepository.Get(x => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == scheduleId
            //    && x.ExamScheduleRegistrationDetail.ExamScheduleRegistration.MemberId == memberId
            //).FirstOrDefault();

            //CaseSetting caseSetting = caseSettingRepository.Get(x => x.CourseId == courseId).Where(x =>
            //    (x.UsedUntil != null && tempExamCase != null && x.UsedUntil > tempExamCase.GeneratedAt) || x.ValidTo == null)
            //    .OrderBy(x => x.UsedUntil).ThenBy(x => x.Id)
            //    .LastOrDefault();

            ////CaseSetting caseSetting = caseSettingRepository.Get(x => x.CourseId == courseId)
            ////        .FirstOrDefault();

            //int score = GetScore(scheduleId, memberId);
            //int pass = caseSetting.PassingGrade;

            //return pass <= score;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Member")]
        public ActionResult Registered(int? CertificationId = null)
        {
            Session["Registered Certification"] = CertificationId;

            return RedirectToAction("Registered");
        }


        [AuthorizeUser(Type = "Admin")]
        public ActionResult GetByPeriod(int id)
        {
            List<Certification> certifications = certificationRepository.Get()
                .Where(x => x.Periods.Where(y => y.Id == id).Count() > 0)
                .Select(x => new Certification
                {
                    Agreement = x.Agreement,
                    Code = x.Code,
                    Duration = x.Duration,
                    Requirement = x.Requirement,
                    Rule = x.Rule,
                    ValidFrom = x.ValidFrom,
                    ValidTo = x.ValidTo,
                    Id = x.Id,
                    Description = x.Description,
                    Name = x.Name,
                    Image = x.Image
                })
                .ToList();

            return ResponseJson("success", JsonSerialize(certifications));
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult GetByCourse(int id)
        {
            List<Certification> certifications = certificationRepository.Get()
                .Where(x => x.Courses.Where(y => y.Id == id).Count() > 0)
                .Select(x => new Certification
                {
                    Agreement = x.Agreement,
                    Code = x.Code,
                    Duration = x.Duration,
                    Requirement = x.Requirement,
                    Rule = x.Rule,
                    ValidFrom = x.ValidFrom,
                    ValidTo = x.ValidTo,
                    Id = x.Id,
                    Description = x.Description,
                    Name = x.Name,
                    Image = x.Image
                })
                .ToList();

            return ResponseJson("success", JsonSerialize(certifications));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin|Tutor|Member")]
        public ActionResult GetCourses(int id)
        {
            List<Course> courses = certificationRepository.Find(id).Courses
                .Select(x => new Course
                {
                    Id = x.Id,
                    Name = x.Name
                }).ToList();

            return ResponseJson("select", JsonSerialize(courses));
        }
    }
}