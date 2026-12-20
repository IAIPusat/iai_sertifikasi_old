using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.Syllabus;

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
			int certification = int.Parse((formCollection["CertificationId"].ToString() == "") ? "-1" : formCollection["CertificationId"].ToString());
			int course = int.Parse((formCollection["CourseId"].ToString() == "") ? "-1" : formCollection["CourseId"].ToString());
			bool WithTrash = bool.Parse(formCollection["WithTrash"].ToString());
			IndexViewModel indexViewModel = new IndexViewModel();
			indexViewModel.Syllabuses = (WithTrash ? (from x in syllabusRepository.Get()
													  where (course == -1 || x.CourseId == course) && (certification == -1 || x.Course.CertificationId == certification)
													  select x).ToList() : (from x in syllabusRepository.GetActive()
																			where (course == -1 || x.CourseId == course) && (certification == -1 || x.Course.CertificationId == certification)
																			select x).ToList());
			indexViewModel.WithTrash = WithTrash;
			indexViewModel.Certifications = certificationRepository.GetActive();
			indexViewModel.Courses = ((certification == -1) ? new List<Course>() : courseRepository.Get((Course x) => x.CertificationId == certification).ToList());
			IndexViewModel data = indexViewModel;
			base.TempData["Certification"] = certification;
			base.TempData["Course"] = course;
			return View("Index", data);
		}

		[AuthorizeUser(Type = "Admin")]
		public ActionResult Index(bool WithTrash = false)
		{
			IndexViewModel data = new IndexViewModel
			{
				Syllabuses = (WithTrash ? syllabusRepository.Get() : syllabusRepository.GetActive()),
				WithTrash = WithTrash,
				Certifications = certificationRepository.GetActive(),
				Courses = new List<Course>()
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
				base.Session[Key.SYLLABUS_IDS] = data.Ids.Where((KeyValuePair<int, bool> t) => t.Value).ToDictionary((KeyValuePair<int, bool> t) => t.Key, (KeyValuePair<int, bool> t) => t.Value);
				return ResponseJson("redirect", base.Url.Action("Edit"));
			}
			return ResponseJson("redirect", base.Url.Action("Index"));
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
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult Create(CreatePostViewModel data)
		{
			foreach (KeyValuePair<int, string> item in data.SubMaterials)
			{
				data.Syllabus.SyllabusSubMaterials.Add(new SyllabusSubMaterial
				{
					Name = item.Value
				});
			}
			data.Syllabus.Name = data.Syllabus.Material;
			syllabusRepository.Add(data.Syllabus);
			return ResponseJson("successAndRedirect", "Silabus telah disimpan", base.Url.Action("Index"));
		}

		[AuthorizeUser(Type = "Admin")]
		public ActionResult Edit()
		{
			if (base.Session[Key.SYLLABUS_IDS] != null)
			{
				Dictionary<int, bool> ids = (Dictionary<int, bool>)base.Session[Key.SYLLABUS_IDS];
				EditViewModel data = new EditViewModel
				{
					SelectedSyllabuses = syllabusRepository.Get(ids.Select((KeyValuePair<int, bool> x) => x.Key).ToList()),
					Certifications = certificationRepository.GetActive(),
					Courses = courseRepository.Get(),
					Levels = understandingLevelRepository.Get()
				};
				return View(data);
			}
			return RedirectToAction("Index");
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult Edit(EditPostViewModel data)
		{
			Syllabu temp = syllabusRepository.Find(data.Syllabus.Id);
			temp.Name = data.Syllabus.Material;
			temp.CourseId = data.Syllabus.CourseId;
			temp.Material = data.Syllabus.Material;
			temp.UnderstandingLevelId = data.Syllabus.UnderstandingLevelId;
			temp.ValidFrom = data.Syllabus.ValidFrom;
			temp.ValidTo = data.Syllabus.ValidTo;
			foreach (SyllabusSubMaterial item2 in temp.SyllabusSubMaterials.ToList())
			{
				if (data.SubMaterials.Where((KeyValuePair<int, string> x) => x.Key == item2.Id).Count() <= 0)
				{
					syllabusRepository.DeleteSubMaterial(syllabusRepository.GetSubMaterials((SyllabusSubMaterial x) => x.Id == item2.Id).FirstOrDefault());
				}
				else
				{
					item2.Name = data.SubMaterials.Where((KeyValuePair<int, string> x) => x.Key == item2.Id).FirstOrDefault().Value;
				}
			}
			foreach (KeyValuePair<int, string> item in data.SubMaterials.ToList())
			{
				if (temp.SyllabusSubMaterials.Where((SyllabusSubMaterial x) => x.Id == item.Key).Count() <= 0)
				{
					SyllabusSubMaterial sub = new SyllabusSubMaterial
					{
						Name = item.Value
					};
					temp.SyllabusSubMaterials.Add(sub);
				}
			}
			syllabusRepository.Update(temp);
			return ResponseJson("successAndRedirect", "Silabus telah diubah", base.Url.Action("Index"));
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
					Syllabu temp = syllabusRepository.Find(item.Key);
					foreach (SyllabusSubMaterial item2 in temp.SyllabusSubMaterials.ToList())
					{
						syllabusRepository.DeleteSubMaterial(syllabusRepository.GetSubMaterials((SyllabusSubMaterial x) => x.Id == item2.Id).FirstOrDefault());
					}
					syllabusRepository.Delete(temp);
				}
			}
			return ResponseJson("successAndRedirect", "Silabus telah dihapus", base.Url.Action("Index"));
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Tutor")]
		public ActionResult GetSubMaterials(int id)
		{
			List<SyllabusSubMaterial> temp = (from x in syllabusRepository.GetSubMaterials((SyllabusSubMaterial x) => x.SyllabusId == id)
											  select new SyllabusSubMaterial
											  {
												  Id = x.Id,
												  Name = x.Name
											  }).ToList();
			var a = new
			{
				SubMateri = temp,
				Material = syllabusRepository.Find(id).Material,
				UnderstandingLevel = syllabusRepository.Find(id).UnderstandingLevel.Name
			};
			return ResponseJson("success", JsonSerialize(a));
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Tutor")]
		public ActionResult GetByCourse(int id)
		{
			var syllabus = (from x in syllabusRepository.GetActive((Syllabu x) => x.CourseId == id)
							select new
							{
								Id = x.Id,
								Name = x.Name,
								Material = x.Material,
								UnderStandingLevel = x.UnderstandingLevel.Name
							}).ToList();
			return ResponseJson("success", JsonSerialize(syllabus));
		}
	}
}
