using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.Syllabus;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace IAICertification.Controllers
{
    public class SyllabusController : BaseController
    {
        private CertificationRepository certificationRepository;
        private CourseRepository courseRepository;
        private UnderstandingLevelRepository understandingLevelRepository;
        private SyllabusRepository syllabusRepository;

        public SyllabusController()
        {
            certificationRepository = CertificationRepository.GetInstance();
            courseRepository = CourseRepository.GetInstance();
            understandingLevelRepository = UnderstandingLevelRepository.GetInstance();
            syllabusRepository = SyllabusRepository.GetInstance();
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult Search(FormCollection formCollection)
        {
            int certification = Int32.Parse(formCollection["CertificationId"].ToString() == "" ? "-1" : formCollection["CertificationId"].ToString());
            int course = Int32.Parse(formCollection["CourseId"].ToString() == "" ? "-1" : formCollection["CourseId"].ToString()); ;
            bool WithTrash = Boolean.Parse(formCollection["WithTrash"].ToString());

            IndexViewModel data = new IndexViewModel
            {
                Syllabuses = WithTrash ?
                        syllabusRepository.Get().Where(x =>
                            (course == -1 ? true : x.CourseId == course) &&
                            (certification == -1 ? true : x.Course.CertificationId == certification)).ToList() :
                        syllabusRepository.GetActive().Where(x =>
                            (course == -1 ? true : x.CourseId == course) &&
                            (certification == -1 ? true : x.Course.CertificationId == certification)).ToList(),
                WithTrash = WithTrash,
                Certifications = certificationRepository.GetActive(),
                Courses = (certification == -1 ? new List<Course>() : courseRepository.Get(x => x.CertificationId == certification).ToList())
            };

            TempData["Certification"] = certification;
            TempData["Course"] = course;

            return View("Index", data);
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult Index(bool WithTrash = false)
        {
            IndexViewModel data = new IndexViewModel
            {
                Syllabuses = WithTrash ? syllabusRepository.Get() : syllabusRepository.GetActive(),
                WithTrash = WithTrash,
                Certifications = certificationRepository.GetActive(),
                Courses = new List<Course>()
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
                    Session[Key.SYLLABUS_IDS] = data.Ids.Where(t => t.Value)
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
                Certifications = certificationRepository.GetActive(),
                Courses = courseRepository.Get(),
                Levels = understandingLevelRepository.Get()
            };

            return View(data);
        }

        [HttpPost]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Create(CreatePostViewModel data)
        {
            List<Syllabu> temp = syllabusRepository.Get(x => (data.Syllabus.ValidFrom >= x.ValidFrom && !x.ValidTo.HasValue)
                                                            || (data.Syllabus.ValidFrom >= x.ValidFrom && data.Syllabus.ValidFrom <= x.ValidTo.Value)
                                                            || (data.Syllabus.ValidTo.HasValue && data.Syllabus.ValidTo >= x.ValidFrom && data.Syllabus.ValidTo <= x.ValidTo.Value))

            foreach (var item in data.SubMaterials)
            {
                data.Syllabus.SyllabusSubMaterials.Add(new SyllabusSubMaterial
                {
                    Name = item.Value
                });
            }

            syllabusRepository.Add(data.Syllabus);
            return ResponseJson("successAndRedirect", "Silabus telah disimpan", Url.Action("Index"));
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult Edit()
        {
            if (Session[Key.SYLLABUS_IDS] != null)
            {
                Dictionary<int, bool> ids = (Dictionary<int, bool>)Session[Key.SYLLABUS_IDS];
                EditViewModel data = new EditViewModel()
                {
                    SelectedSyllabuses = syllabusRepository.Get(ids.Select(x => x.Key).ToList()),
                    Certifications = certificationRepository.GetActive(),
                    Courses = courseRepository.Get(),
                    Levels = understandingLevelRepository.Get()
                };

                return View(data);
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Edit(EditPostViewModel data)
        {
            Syllabu temp = syllabusRepository.Find(data.Syllabus.Id);
            temp.Name = data.Syllabus.Name;
            temp.CourseId = data.Syllabus.CourseId;
            temp.Material = data.Syllabus.Material;
            temp.UnderstandingLevelId = data.Syllabus.UnderstandingLevelId;
            temp.ValidFrom = data.Syllabus.ValidFrom;
            temp.ValidTo = data.Syllabus.ValidTo;

            foreach (var item in temp.SyllabusSubMaterials.ToList())
            {
                if (data.SubMaterials.Where(x => x.Key == item.Id).Count() <= 0)
                {
                    syllabusRepository.DeleteSubMaterial(syllabusRepository.GetSubMaterials(x => x.Id == item.Id).FirstOrDefault());
                }
                else
                {
                    item.Name = data.SubMaterials.Where(x => x.Key == item.Id).FirstOrDefault().Value;
                }
            }

            foreach (var item in data.SubMaterials.ToList())
            {
                if (temp.SyllabusSubMaterials.Where(x => x.Id == item.Key).Count() <= 0)
                {
                    SyllabusSubMaterial sub = new SyllabusSubMaterial
                    {
                        Name = item.Value,
                    };
                    temp.SyllabusSubMaterials.Add(sub);
                }
            }

            syllabusRepository.Update(temp);
            return ResponseJson("successAndRedirect", "Silabus telah diubah", Url.Action("Index"));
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
                        Syllabu temp = syllabusRepository.Find(item.Key);
                        foreach (var item1 in temp.SyllabusSubMaterials.ToList())
                        {
                            syllabusRepository.DeleteSubMaterial(syllabusRepository.GetSubMaterials(x => x.Id == item1.Id).FirstOrDefault());
                        }
                        syllabusRepository.Delete(temp);
                    }
                }
            };

            return ResponseJson("successAndRedirect", "Silabus telah dihapus", Url.Action("Index"));
        }

        [HttpPost]
        [AuthorizeUser(Type = "Admin")]
        public string GetSubMaterials(int id)
        {
            List<SyllabusSubMaterial> temp = (from x in syllabusRepository.GetSubMaterials(x => x.SyllabusId == id)
                                              select new SyllabusSubMaterial
                                              {
                                                  Id = x.Id,
                                                  Name = x.Name
                                              }).ToList();

            var a = new
            {
                SubMateri = temp,
                syllabusRepository.Find(id).Material,
                UnderstandingLevel = syllabusRepository.Find(id).UnderstandingLevel.Name
            };

            return JsonSerialize(a);
        }

        [HttpPost]
        [AuthorizeUser(Type = "Admin")]
        public string GetByCourse(int id)
        {
            var syllabus = (from x in syllabusRepository.Get(x => x.CourseId == id)
                            select new
                            {
                                x.Id,
                                x.Name,
                                x.Material,
                                UnderStandingLevel = x.UnderstandingLevel.Name
                            }).ToList();

            return JsonSerialize(syllabus);
        }
    }
}