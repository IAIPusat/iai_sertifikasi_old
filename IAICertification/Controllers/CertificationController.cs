// IAICertification, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null
// IAICertification.Controllers.CertificationController
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Controllers;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.Certification;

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
		IndexViewModel data = new IndexViewModel
		{
			Certifications = (WithTrash ? certificationRepository.Get() : certificationRepository.GetActive()),
			WithTrash = WithTrash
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
			base.Session[Key.CERTIFICATION_IDS] = data.Ids.Where((KeyValuePair<int, bool> t) => t.Value).ToDictionary((KeyValuePair<int, bool> t) => t.Key, (KeyValuePair<int, bool> t) => t.Value);
			return ResponseJson("redirect", base.Url.Action("Edit"));
		}
		return ResponseJson("redirect", base.Url.Action("Index"));
	}

	[AuthorizeUser(Type = "Admin")]
	public ActionResult Create()
	{
		base.Session["TEMP_PHOTO"] = null;
		CreateViewModel data = new CreateViewModel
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
		data.Certification.DocumentTypes = documentTypeRepository.Get(data.Certification.DocumentTypes.Select((DocumentType x) => x.Id).ToList());
		data.Certification.Image = ((base.Session["TEMP_PHOTO"] == null || base.Session["TEMP_PHOTO"].ToString() == "") ? null : base.Session["TEMP_PHOTO"].ToString());
		certificationRepository.Add(data.Certification);
		return ResponseJson("successAndRedirect", "Sertifikasi telah disimpan", base.Url.Action("Index"));
	}

	[AuthorizeUser(Type = "Admin")]
	public ActionResult Edit()
	{
		base.Session["TEMP_PHOTO"] = null;
		if (base.Session[Key.CERTIFICATION_IDS] != null)
		{
			Dictionary<int, bool> ids = (Dictionary<int, bool>)base.Session[Key.CERTIFICATION_IDS];
			EditViewModel data = new EditViewModel
			{
				SelectedCertifications = certificationRepository.Get(ids.Select((KeyValuePair<int, bool> x) => x.Key).ToList()),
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
		certification.Image = ((base.Session["TEMP_PHOTO"] == null || base.Session["TEMP_PHOTO"].ToString() == "") ? certification.Image : base.Session["TEMP_PHOTO"].ToString());
		foreach (Course item6 in certification.Courses.ToList())
		{
			if (data.Certification.Courses.Where((Course x) => x.Id == item6.Id).Count() <= 0)
			{
				courseRepository.RemoveHistory(item6);
				courseRepository.Delete(item6);
				continue;
			}
			Course c = data.Certification.Courses.Where((Course x) => x.Id == item6.Id).FirstOrDefault();
			item6.Name = c.Name;
			item6.Description = c.Description;
			if (item6.CourseHistories.LastOrDefault().CorrectorCount != c.CourseHistories.LastOrDefault().CorrectorCount)
			{
				item6.CourseHistories.LastOrDefault().ValidTo = DateTime.Now;
				item6.CourseHistories.Add(new CourseHistory
				{
					CorrectorCount = c.CourseHistories.LastOrDefault().CorrectorCount
				});
			}
		}
		foreach (Course item in data.Certification.Courses.ToList())
		{
			if (item.Id == 0)
			{
				certification.Courses.Add(item);
			}
		}
		foreach (CertificationMembershipType item5 in certification.CertificationMembershipTypes.ToList())
		{
			if (data.Certification.CertificationMembershipTypes.Where((CertificationMembershipType x) => x.MembershipTypeId == item5.MembershipTypeId).Count() <= 0)
			{
				certificationRepository.RemoveMembershipType(item5);
				continue;
			}
			item5.Packet = data.Certification.CertificationMembershipTypes.Where((CertificationMembershipType x) => x.MembershipTypeId == item5.MembershipTypeId).FirstOrDefault().Packet;
		}
		foreach (CertificationMembershipType item4 in data.Certification.CertificationMembershipTypes.ToList())
		{
			if (certification.CertificationMembershipTypes.Where((CertificationMembershipType x) => x.MembershipTypeId == item4.MembershipTypeId).Count() <= 0)
			{
				certification.CertificationMembershipTypes.Add(item4);
			}
		}
		data.Certification.DocumentTypes = data.Certification.DocumentTypes ?? new List<DocumentType>();
		foreach (DocumentType item3 in certification.DocumentTypes.ToList())
		{
			if (data.Certification.DocumentTypes.Where((DocumentType x) => x.Id == item3.Id).Count() <= 0)
			{
				certification.DocumentTypes.Remove(item3);
			}
		}
		foreach (DocumentType item2 in data.Certification.DocumentTypes.ToList())
		{
			if (certification.DocumentTypes.Where((DocumentType x) => x.Id == item2.Id).Count() <= 0)
			{
				DocumentType documentType = documentTypeRepository.Find(item2.Id);
				certification.DocumentTypes.Add(documentType);
			}
		}
		certificationRepository.Update(certification);
		return ResponseJson("successAndRedirect", "Sertifikasi telah diubah", base.Url.Action("Index"));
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
				Certification certification = certificationRepository.Find(item.Key);
				foreach (Course c in certification.Courses)
				{
					certificationRepository.RemoveCourseHistories(c.CourseHistories);
				}
				certificationRepository.RemoveCourses(certification.Courses);
				certificationRepository.RemoveMembershipTypes(certification.CertificationMembershipTypes);
				certification.DocumentTypes.Clear();
				certificationRepository.Delete(certification);
			}
		}
		return ResponseJson("successAndRedirect", "Sertifikasi telah dihapus", base.Url.Action("Index"));
	}

	[AuthorizeUser(Type = "Member")]
	public ActionResult Registered()
	{
		string memberId = ((Member)base.Session[Key.MEMBER]).Id;
		int id = ((base.Session["Registered Certification"] == null) ? (-1) : ((int)base.Session["Registered Certification"]));
		RegisteredViewModel data = new RegisteredViewModel();
		data.Courses = (from x in examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.ExamScheduleRegistration.MemberId == memberId && ((id < 0) ? true : (x.ExamScheduleLocation.ExamSchedule.Course.CertificationId == id)))
						where IsPass(x.ExamScheduleLocation.ExamScheduleId, x.ExamScheduleRegistration.MemberId) == "Lulus"
						where x.ExamScheduleRegistration.Date >= x.ExamScheduleLocation.ExamSchedule.Course.Certification.CertificationMembers.Where((CertificationMember y) => y.MemberId == memberId).LastOrDefault().Date
						select x.ExamScheduleLocation.ExamSchedule.Course).Distinct().ToList();
		if (base.Session["Registered Certification"] != null)
		{
			base.TempData["CertificationId"] = id;
			base.Session["Registered Certification"] = null;
		}
		return View(data);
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

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Member")]
	public ActionResult Registered(int? CertificationId = null)
	{
		base.Session["Registered Certification"] = CertificationId;
		return RedirectToAction("Registered");
	}

	[AuthorizeUser(Type = "Admin")]
	public ActionResult GetByPeriod(int id)
	{
		List<Certification> certifications = (from x in certificationRepository.Get()
											  where x.Periods.Where((Period y) => y.Id == id).Count() > 0
											  select new Certification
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
											  }).ToList();
		return ResponseJson("success", JsonSerialize(certifications));
	}

	[AuthorizeUser(Type = "Admin")]
	public ActionResult GetByCourse(int id)
	{
		List<Certification> certifications = (from x in certificationRepository.Get()
											  where x.Courses.Where((Course y) => y.Id == id).Count() > 0
											  select new Certification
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
											  }).ToList();
		return ResponseJson("success", JsonSerialize(certifications));
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Admin")]
	public ActionResult GetCoursesAdmin(int id)
	{
		return GetCoursesAdminTutorMember(id);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Tutor")]
	public ActionResult GetCoursesTutor(int id)
	{
		return GetCoursesAdminTutorMember(id);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Member")]
	public ActionResult GetCoursesMember(int id)
	{
		return GetCoursesAdminTutorMember(id);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Admin|Tutor|Member")]
	public ActionResult GetCoursesAdminTutorMember(int id)
	{
		List<Course> courses = certificationRepository.Find(id).Courses.Select((Course x) => new Course
		{
			Id = x.Id,
			Name = x.Name
		}).ToList();
		return ResponseJson("select", JsonSerialize(courses));
	}
}
