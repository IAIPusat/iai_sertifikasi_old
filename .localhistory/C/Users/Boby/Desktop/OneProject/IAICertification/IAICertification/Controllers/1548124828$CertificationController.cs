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

        public CertificationController()
        {
            certificationRepository = CertificationRepository.GetInstance();
            courseRepository = CourseRepository.GetInstance();
            documentTypeRepository = DocumentTypeRepository.GetInstance();
            membershipTypeRepository = MembershipTypeRepository.GetInstance();
            examScheduleRegistrationRepository = ExamScheduleRegistrationRepository.GetInstance();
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
            certification.Image = Session["TEMP_PHOTO"] == null || Session["TEMP_PHOTO"].ToString() == "" ? certification.Image : Session["TEMP_PHOTO"].ToString();

            foreach (var item in certification.Courses.ToList())
            {
                if (data.Certification.Courses.Where(x => x.Id == item.Id).Count() <= 0)
                {
                    courseRepository.Delete(item);
                }
                else
                {
                    Course c = data.Certification.Courses.Where(x => x.Id == item.Id).FirstOrDefault();
                    item.Name = c.Name;
                    item.CorrectorCount = c.CorrectorCount;
                    item.Description = c.Description;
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

        [HttpPost]
        [AuthorizeUser(Type = "Member")]
        public ActionResult Registered(int CertificationId)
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