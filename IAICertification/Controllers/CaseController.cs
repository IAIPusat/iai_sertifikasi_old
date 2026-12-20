// IAICertification, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null
// IAICertification.Controllers.CaseController
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Web;
using System.Web.Mvc;
using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Controllers;
using IAICertification.Extensions;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.Case;

public class CaseController : BaseController
{
	private CaseRoleRepository caseRoleRepository;

	private CaseTypeRepository caseTypeRepository;

	private CertificationRepository certificationRepository;

	private CourseRepository courseRepository;

	private CaseRepository caseRepository;

	private CaseDifficultyRepository caseDifficultyRepository;

	private NotificationRepository notificationRepository;

	private EmailRepository emailRepository;

	private CaseMakingRepository caseMakingRepository;

	public CaseController()
	{
		caseRoleRepository = CaseRoleRepository.GetInstance();
		caseTypeRepository = CaseTypeRepository.GetInstance();
		certificationRepository = CertificationRepository.GetInstance();
		courseRepository = CourseRepository.GetInstance();
		caseRepository = CaseRepository.GetInstance();
		caseDifficultyRepository = CaseDifficultyRepository.GetInstance();
		notificationRepository = NotificationRepository.GetInstance();
		emailRepository = EmailRepository.GetInstance();
		caseMakingRepository = CaseMakingRepository.GetInstance();
	}

	[AuthorizeUser(Type = "Tutor")]
	public User CurrTutor()
	{
		return (User)base.Session[Key.TUTOR];
	}

	[AuthorizeUser(Type = "Reviewer")]
	public User CurrReviewer()
	{
		return (User)base.Session[Key.REVIEWER];
	}

	[AuthorizeUser(Type = "Admin")]
	public ActionResult Index()
	{
		List<CaseMaking> caseHeaders = null;
		DateTime now = DateTime.Now.Date;
		string display = base.Request.Params["DisplayHistory"] ?? "";
		caseHeaders = ((base.Session["Search Case"] == null) ? (from x in caseMakingRepository.Get()
																where x.CaseMakerDetails.Sum((CaseMakerDetail y) => y.Cases.Where((Case z) => z.CaseReviews.Count() > 0 && z.CaseStatus() == Enums.CaseStatusDesc.Diterima.ToString() && (display == "display" || ((z.EfectiveStartDate <= now || !z.EfectiveStartDate.HasValue) && (z.EfectiveEndDate >= now || !z.EfectiveEndDate.HasValue) && (z.ExpiredDate >= now || !z.ExpiredDate.HasValue)))).Count()) > 0
																select x).ToList() : ((List<CaseMaking>)base.Session["Search Case"]));
		IndexViewModel viewModel = new IndexViewModel
		{
			CaseHeaders = caseHeaders,
			DisplayHistory = base.Request.Params["DisplayHistory"],
			CaseDifficulties = caseDifficultyRepository.Get(),
			Certifications = certificationRepository.GetActive(),
			CaseRoles = caseRoleRepository.Get(),
			CaseTypes = caseTypeRepository.Get()
		};
		if (base.Session["SearchCaseViewModel"] != null)
		{
			SearchCaseViewModel data = (SearchCaseViewModel)base.Session["SearchCaseViewModel"];
			base.TempData["Certification"] = data.CertificationId;
			base.TempData["Course"] = data.CourseId;
			base.TempData["CaseType"] = data.CaseTypeId;
			base.TempData["CaseRole"] = data.CaseRoleId;
			if (viewModel.DisplayHistory != "no")
			{
				viewModel.DisplayHistory = data.DisplayHistory;
			}
		}
		base.Session["Search Case"] = null;
		base.Session["SearchCaseViewModel"] = null;
		return View(viewModel);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Admin")]
	public ActionResult Index(IndexViewModel data)
	{
		if (base.ModelState.IsValid && data.Ids.Where((KeyValuePair<string, bool> t) => t.Value).Count() > 0)
		{
			base.Session[Key.CASE_EXPIRE_SETTING_IDS] = data.Ids.Where((KeyValuePair<string, bool> t) => t.Value).ToDictionary((KeyValuePair<string, bool> t) => t.Key, (KeyValuePair<string, bool> t) => t.Value);
			return ResponseJson("redirect", base.Url.Action("Expire"));
		}
		return ResponseJson("redirect", base.Url.Action("Index"));
	}

	[AuthorizeUser(Type = "Tutor")]
	public ActionResult GetTutorCases(int id)
	{
		CaseMakerDetail caseMakerDetail = caseMakingRepository.GetCaseMakerDetail((CaseMakerDetail x) => x.Id == id).FirstOrDefault();
		List<TutorCaseViewModel> cases = new List<TutorCaseViewModel>();
		if (caseMakerDetail == null)
		{
			return ResponseJson("success", JsonSerialize(cases));
		}
		List<TutorCaseViewModel> multipleChoiceCases = (from x in caseMakerDetail.Cases.SelectMany((Case x) => x.CaseChoices)
														select new TutorCaseViewModel
														{
															Id = x.CaseId,
															Question = x.Case.Question,
															Answer = x.Answer,
															GroupId = x.Case.GroupId,
															CaseRole = x.Case.CaseMakerDetail.CaseMaking.CaseRole.Name,
															CaseType = x.Case.CaseMakerDetail.CaseMaking.CaseType.Name,
															CaseDifficulty = x.Case.CaseDifficulty.Name,
															Certification = x.Case.CaseMakerDetail.CaseMaking.Course.Certification.Name,
															Course = x.Case.CaseMakerDetail.CaseMaking.Course.Name
														}).ToList();
		cases.AddRange(multipleChoiceCases);
		List<TutorCaseViewModel> essayCases = (from x in caseMakerDetail.Cases
											   where x.CaseChoices.Count <= 0
											   select new TutorCaseViewModel
											   {
												   Id = x.Id,
												   Question = x.Question,
												   Answer = x.Answer,
												   GroupId = x.GroupId,
												   CaseRole = x.CaseMakerDetail.CaseMaking.CaseRole.Name,
												   CaseType = x.CaseMakerDetail.CaseMaking.CaseType.Name,
												   CaseDifficulty = x.CaseDifficulty.Name,
												   Certification = x.CaseMakerDetail.CaseMaking.Course.Certification.Name,
												   Course = x.CaseMakerDetail.CaseMaking.Course.Name
											   }).ToList();
		cases.AddRange(essayCases);
		return ResponseJson("success", JsonSerialize(cases));
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Admin")]
	public ActionResult SearchCase(SearchCaseViewModel data)
	{
		DateTime now = DateTime.Now.Date;
		string display = data.DisplayHistory ?? "";
		base.Session["Search Case"] = (from x in caseMakingRepository.Get((CaseMaking x) => ((data.CertificationId == 0) ? true : (x.Course.CertificationId == data.CertificationId)) && ((data.CourseId == 0) ? true : (x.CourseId == data.CourseId)) && ((data.CaseTypeId == 0) ? true : (x.CaseTypeId == data.CaseTypeId)) && ((data.CaseRoleId == 0) ? true : (x.CaseRoleId == data.CaseRoleId)))
									   where x.CaseMakerDetails.Sum((CaseMakerDetail y) => y.Cases.Where((Case z) => z.CaseReviews.Count() > 0 && z.CaseStatus() == Enums.CaseStatusDesc.Diterima.ToString() && (display == "display" || ((z.EfectiveStartDate <= now || !z.EfectiveStartDate.HasValue) && (z.EfectiveEndDate >= now || !z.EfectiveEndDate.HasValue) && (z.ExpiredDate >= now || !z.ExpiredDate.HasValue)))).Count()) > 0
									   select x).ToList();
		base.Session["SearchCaseViewModel"] = data;
		return RedirectToAction("Index");
	}

	[AuthorizeUser(Type = "Tutor")]
	public ActionResult Edit()
	{
		base.Session["TEMP_PHOTO"] = null;
		int userId = CurrTutor().Id;
		DateTime curr = DateTime.Now.Date;
		List<CaseMakerDetail> caseMakerDetails = (from x in caseMakingRepository.GetCaseMakerDetail((CaseMakerDetail x) => x.User.Id == userId && x.StartDate <= curr && x.EndDate >= curr)
												  where x.Cases.Where((Case y) => y.CaseReviews.Count() <= 0).Count() > 0 || x.Cases.Where((Case y) => y.CaseStatus() != Enums.CaseStatusDesc.Diterima.ToString() && y.CaseReviews.Count() > 0 && y.CaseReviews.LastOrDefault().ReviewDate.Date.AddDays(14.0) >= DateTime.Now.Date).Count() > 0
												  select x).Distinct().ToList();
		EditViewModel data = new EditViewModel
		{
			CaseMakerDetails = caseMakerDetails,
			CaseDifficulties = caseDifficultyRepository.Get(),
			CaseId = (int)(base.Session[Key.REVISION_CASE_ID] ?? ((object)0))
		};
		base.Session[Key.REVISION_CASE_ID] = null;
		return View(data);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Tutor")]
	public ActionResult Edit(EditPostViewModel temp)
	{
		Case old = caseRepository.Find(temp.Case.Id);
		Case backup = (from x in caseRepository.Get((Case x) => x.Id == temp.Case.Id)
					   select new Case
					   {
						   Id = x.Id,
						   Answer = x.Answer,
						   CaseChoiceId = x.CaseChoiceId,
						   CaseDifficultyId = x.CaseDifficultyId,
						   CaseMakerDetailId = x.CaseMakerDetailId,
						   CreatedDate = x.CreatedDate,
						   Duration = x.Duration,
						   EfectiveEndDate = x.EfectiveEndDate,
						   EfectiveStartDate = x.EfectiveStartDate,
						   ExpiredDate = x.ExpiredDate,
						   Question = x.Question,
						   Reference = x.Reference,
						   SyllabusSubMaterialId = x.SyllabusSubMaterialId,
						   Image = x.Image,
						   AnswerImage = x.AnswerImage
					   }).FirstOrDefault();
		backup.CaseChoices = old.CaseChoices.Select((CaseChoice x) => new CaseChoice
		{
			Id = x.Id,
			Answer = x.Answer,
			AnswerImage = x.AnswerImage
		}).ToList();
		CaseHistory ch = new CaseHistory
		{
			CaseId = old.Id,
			Date = DateTime.Now,
			Changes = JsonSerialize(backup),
			Notes = temp.Notes
		};
		caseRepository.AddHistory(ch);
		old.CaseDifficultyId = temp.Case.CaseDifficultyId;
		old.Question = temp.Case.Question;
		old.Reference = temp.Case.Reference;
		old.SyllabusSubMaterialId = temp.Case.SyllabusSubMaterialId;
		old.UpdatedDate = DateTime.Now;
		CaseType c = caseTypeRepository.Find(old.CaseMakerDetail.CaseMaking.CaseTypeId);
		if (c.Name.ToLower() == "kasus")
		{
			temp.Case.Answer = temp.CaseAnswer;
		}
		int idx = 0;
		int choice = 0;
		if (old.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "pilihan ganda")
		{
			foreach (CaseChoice item3 in temp.Case.CaseChoices.ToList())
			{
				if (item3.Id == temp.Case.CaseChoiceId)
				{
					choice = idx;
				}
				if (old.CaseChoices.Where((CaseChoice x) => x.Id == item3.Id).Count() > 0)
				{
					old.CaseChoices.Where((CaseChoice x) => x.Id == item3.Id).First().Answer = item3.Answer;
					old.CaseChoices.Where((CaseChoice x) => x.Id == item3.Id).First().AnswerImage = item3.AnswerImage;
				}
				else
				{
					item3.Id = 0;
					old.CaseChoices.Add(item3);
				}
				idx++;
			}
			foreach (CaseChoice item2 in old.CaseChoices.ToList())
			{
				if (temp.Case.CaseChoices.Where((CaseChoice x) => x.Id == item2.Id).Count() <= 0)
				{
					caseRepository.RemoveChoice(item2);
				}
			}
		}
		else
		{
			old.Answer = temp.Case.Answer;
			old.AnswerImage = temp.Case.AnswerImage;
		}
		old.GroupId = temp.Case.GroupId;
		old.Image = ((base.Session["DELETE_PHOTO"] != null && (bool)base.Session["DELETE_PHOTO"]) ? null : ((temp.Case.Image != null && temp.Case.Image != "") ? temp.Case.Image : old.Image));
		base.Session["DELETE_PHOTO"] = null;
		caseRepository.Update(old);
		if (old.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "pilihan ganda")
		{
			old.CaseChoiceId = old.CaseChoices.ElementAt(choice).Id;
			caseRepository.Update(old);
		}
		Case ca = caseRepository.Find(temp.Case.Id);
		Email e = emailRepository.Find(1007).Clone();
		string content_ori = e.Content;
		string content = e.Content;
		foreach (CaseReviewerDetail item in ca.CaseMakerDetail.CaseMaking.CaseReviewerDetails.ToList())
		{
			int skip = caseMakingRepository.GetCaseReviewerDetail((CaseReviewerDetail x) => x.Id < item.Id && x.CaseMakingId == item.CaseMakingId).Sum((CaseReviewerDetail x) => x.Count);
			int a = ca.CaseIndex();
			if (a >= skip && a < skip + item.Count)
			{
				content = content_ori;
				content = content.Replace("{TIPESOAL}", item.CaseMaking.CaseRole.Name.ToLower());
				content = content.Replace("{JENISSOAL}", item.CaseMaking.CaseType.Name.ToLower());
				content = content.Replace("{SERTIFIKASI}", item.CaseMaking.Course.Certification.Name.ToLower());
				content = content.Replace("{SUBJEKUJIAN}", item.CaseMaking.Course.Name.ToLower());
				content = content.Replace("{IDSOAL}", ca.Id.ToString());
				Notification i = new Notification
				{
					From = CurrTutor().Id.ToString(),
					To = item.UserId.ToString(),
					Subject = "Pembuatan Soal",
					SendOn = DateTime.Now,
					Content = content
				};
				notificationRepository.Add(i);
				e.Content = content;
				SendEmail(item.User.Email, e);
				SendEmail(item.User.EmailIAI, e);
			}
		}
		return ResponseJson("successAndRedirect", "Soal telah diubah", base.Url.Action("CaseMaking", "CaseMaking"));
	}

	[AuthorizeUser(Type = "Admin")]
	public ActionResult Detail(string data)
	{
		if (data == null || data == "")
		{
			return View();
		}
		DetailViewModel temp = new DetailViewModel();
		temp.Cases = new List<Case>();
		string[] listToken = data.Split(' ');
		string templistToken = listToken[0];
		List<Case> cases = caseRepository.Get((Case x) => x.Question.Contains(templistToken));
		string[] array = listToken;
		foreach (string item in array)
		{
			cases = cases.Where((Case x) => x.Question.Contains(item)).ToList();
		}
		temp.Cases = cases;
		return View(temp);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Admin")]
	public ActionResult Detail(Case data)
	{
		Case temp = caseRepository.Find(data.Id);
		temp.Question = data.Question;
		temp.Image = data.Image;
		if (temp.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower() == "pilihan ganda")
		{
			for (int i = 0; i < temp.CaseChoices.Count; i++)
			{
				temp.CaseChoices.ElementAt(i).Answer = data.CaseChoices.ElementAt(i).Answer;
				temp.CaseChoices.ElementAt(i).AnswerImage = data.CaseChoices.ElementAt(i).AnswerImage;
			}
		}
		caseRepository.Update(temp);
		return ResponseJson("successAndRedirect", "Soal telah berhasil diubah", base.Url.Action("Detail"));
	}

	public Expression<Func<Case, bool>> where(Expression<Func<Case, bool>> where)
	{
		return where;
	}

	[AuthorizeUser(Type = "Tutor|Reviewer")]
	public void SendEmail(string to, Email e)
	{
		if (to != null && to != "")
		{
			e.Send(to);
		}
	}

	[AuthorizeUser(Type = "Tutor")]
	public ActionResult Create(int id = -1)
	{
		base.Session["TEMP_PHOTO"] = null;
		int userId = CurrTutor().Id;
		DateTime curr = DateTime.Now.Date;
		List<CaseMakerDetail> caseMakerDetails = (from x in caseMakingRepository.GetCaseMakerDetail((CaseMakerDetail x) => x.User.Id == userId && x.StartDate <= curr && x.EndDate >= curr && x.Cases.Count() < x.Count)
												  where x.StartDate <= DateTime.Now.Date
												  where x.EndDate >= DateTime.Now.Date
												  select x).Distinct().ToList();
		CreateViewModel data = new CreateViewModel
		{
			CaseRoles = caseMakerDetails.Select((CaseMakerDetail x) => x.CaseMaking.CaseRole).Distinct().ToList(),
			CaseTypes = caseMakerDetails.Select((CaseMakerDetail x) => x.CaseMaking.CaseType).Distinct().ToList(),
			Certifications = caseMakerDetails.Select((CaseMakerDetail x) => x.CaseMaking.Course.Certification).Distinct().ToList(),
			Courses = caseMakerDetails.Select((CaseMakerDetail x) => x.CaseMaking.Course).Distinct().ToList(),
			CaseDifficulties = caseDifficultyRepository.Get(),
			HasTask = (caseMakerDetails.Count() > 0)
		};
		if (base.Session["CASE_MAKING_STILL"] != null)
		{
			CreatePostViewModel temp = (CreatePostViewModel)base.Session["CASE_MAKING_STILL"];
			base.TempData["Course"] = temp.CourseId;
			base.TempData["Certification"] = courseRepository.Find(temp.CourseId).CertificationId;
			base.TempData["CaseRole"] = temp.CaseRoleId;
			base.TempData["CaseType"] = temp.CaseTypeId;
			base.Session["CASE_MAKING_STILL"] = null;
		}
		CaseMakerDetail d = caseMakingRepository.GetCaseMakerDetail((CaseMakerDetail x) => x.Id == id).FirstOrDefault();
		if (d != null)
		{
			base.TempData["Course"] = d.CaseMaking.CourseId;
			base.TempData["Certification"] = courseRepository.Find(d.CaseMaking.CourseId).CertificationId;
			base.TempData["CaseRole"] = d.CaseMaking.CaseRoleId;
			base.TempData["CaseType"] = d.CaseMaking.CaseTypeId;
		}
		return View(data);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Tutor")]
	public ActionResult Create(CreatePostViewModel temp)
	{
		CaseType c = caseTypeRepository.Find(temp.CaseTypeId);
		if (c.Name.ToLower() == "kasus")
		{
			temp.Case.Answer = temp.CaseAnswer;
		}
		CaseChoice a = null;
		if (caseTypeRepository.Find(temp.CaseTypeId).Name.ToLower() == "pilihan ganda")
		{
			a = temp.Case.CaseChoices.ElementAt(temp.Case.CaseChoiceId.Value);
		}
		else
		{
			temp.Case.CaseChoice = null;
			temp.Case.CaseChoices = new List<CaseChoice>();
		}
		temp.Case.CreatedDate = DateTime.Now;
		int user_id = CurrTutor().Id;
		temp.Case.CaseMakerDetailId = (from x in caseMakingRepository.GetCaseMakerDetail((CaseMakerDetail x) => x.UserId == user_id)
									   where x.CaseMaking.CourseId == temp.CourseId
									   where x.CaseMaking.CaseRoleId == temp.CaseRoleId
									   where x.CaseMaking.CaseTypeId == temp.CaseTypeId
									   where x.Count > x.Cases.Count()
									   where x.StartDate <= DateTime.Now.Date
									   where x.EndDate >= DateTime.Now.Date
									   select x).FirstOrDefault().Id;
		temp.Case.CaseChoiceId = null;
		temp.Case.Image = ((temp.Case.Image == null || temp.Case.Image == "") ? null : temp.Case.Image);
		caseRepository.Add(temp.Case);
		if (caseTypeRepository.Find(temp.CaseTypeId).Name.ToLower() == "pilihan ganda")
		{
			temp.Case.CaseChoiceId = temp.Case.CaseChoices.Where((CaseChoice x) => x.Answer == a.Answer).FirstOrDefault().Id;
			caseRepository.Update(temp.Case);
		}
		int userId = CurrTutor().Id;
		DateTime curr = DateTime.Now.Date;
		int count = (from x in caseMakingRepository.GetCaseMakerDetail((CaseMakerDetail x) => x.User.Id == userId && x.StartDate <= curr && x.EndDate >= curr && x.Cases.Count() < x.Count).Distinct().ToList()
					 where x.CaseMaking.CourseId == temp.CourseId && x.CaseMaking.CaseRoleId == temp.CaseRoleId && x.CaseMaking.CaseTypeId == temp.CaseTypeId
					 select x).Count();
		if (count > 0)
		{
			base.Session["CASE_MAKING_STILL"] = temp;
		}
		Email e = emailRepository.Find(1007).Clone();
		string content_ori = e.Content;
		string content = e.Content;
		foreach (CaseReviewerDetail item in caseMakingRepository.GetCaseMakerDetail((CaseMakerDetail x) => x.Id == temp.Case.CaseMakerDetailId).FirstOrDefault().CaseMaking.CaseReviewerDetails.ToList())
		{
			int skip = caseMakingRepository.GetCaseReviewerDetail((CaseReviewerDetail x) => x.Id < item.Id && x.CaseMakingId == item.CaseMakingId).Sum((CaseReviewerDetail x) => x.Count);
			int idx = temp.Case.CaseIndex();
			if (idx >= skip && idx < skip + item.Count)
			{
				content = content_ori;
				content = content.Replace("{TIPESOAL}", item.CaseMaking.CaseRole.Name.ToLower());
				content = content.Replace("{JENISSOAL}", item.CaseMaking.CaseType.Name.ToLower());
				content = content.Replace("{SERTIFIKASI}", item.CaseMaking.Course.Certification.Name.ToLower());
				content = content.Replace("{SUBJEKUJIAN}", item.CaseMaking.Course.Name.ToLower());
				content = content.Replace("{IDSOAL}", temp.Case.Id.ToString());
				Notification i = new Notification
				{
					From = CurrTutor().Id.ToString(),
					To = item.UserId.ToString(),
					Subject = "Pembuatan Soal",
					SendOn = DateTime.Now,
					Content = content
				};
				notificationRepository.Add(i);
				e.Content = content;
				SendEmail(item.User.Email, e);
				SendEmail(item.User.EmailIAI, e);
			}
		}
		return ResponseJson("successAndRedirect", "Soal telah disimpan", base.Url.Action("Create"));
	}

	[AuthorizeUser(Type = "Reviewer")]
	public ActionResult Review(int id, int reviewerId)
	{
		CaseReviewerDetail review = caseMakingRepository.GetCaseReviewerDetail((CaseReviewerDetail x) => x.Id == reviewerId).FirstOrDefault();
		Case caseToReview = caseRepository.Find(id);
		CaseHistory history = caseToReview.CaseHistories.OrderBy((CaseHistory x) => x.Date).LastOrDefault();
		string notes = ((history == null) ? "" : history.Notes);
		ReviewViewModel data = new ReviewViewModel
		{
			reviewerDetail = review,
			caseToReview = caseToReview,
			Notes = notes
		};
		return View(data);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Reviewer")]
	public ActionResult Review(CaseReview caseReview)
	{
		caseReview.ReviewDate = DateTime.Now;
		caseRepository.AddReview(caseReview);
		Case c = caseRepository.Find(caseReview.CaseId);
		Email e = emailRepository.Find(1009).Clone();
		string content = e.Content;
		content = content.Replace("{TIPESOAL}", c.CaseMakerDetail.CaseMaking.CaseRole.Name.ToLower());
		content = content.Replace("{JENISSOAL}", c.CaseMakerDetail.CaseMaking.CaseType.Name.ToLower());
		content = content.Replace("{SERTIFIKASI}", c.CaseMakerDetail.CaseMaking.Course.Certification.Name.ToLower());
		content = content.Replace("{SUBJEKUJIAN}", c.CaseMakerDetail.CaseMaking.Course.Name.ToLower());
		content = content.Replace("{IDSOAL}", c.Id.ToString());
		content = content.Replace("{STATUS}", (caseReview.Status == 1) ? "diterima" : ((caseReview.Status == -1) ? "ditolak" : "revisi"));
		Notification i = new Notification
		{
			From = CurrReviewer().Id.ToString(),
			To = c.CaseMakerDetail.UserId.ToString(),
			Subject = "Review Soal",
			SendOn = DateTime.Now,
			Content = content
		};
		notificationRepository.Add(i);
		e.Content = content;
		SendEmail(c.CaseMakerDetail.User.EmailIAI, e);
		SendEmail(c.CaseMakerDetail.User.Email, e);
		return ResponseJson("successAndRedirect", "Review soal berhasil disimpan", base.Url.Action("CaseReviewDetail", "CaseMaking") + "?id=" + caseReview.CaseReviewerDetailId);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Tutor")]
	public ActionResult GetCaseMakingSpecification(CreatePostViewModel temp)
	{
		int userId = CurrTutor().Id;
		DateTime curr = DateTime.Now.Date;
		List<CaseMakerDetail> caseMakerDetails_1 = caseMakingRepository.GetCaseMakerDetail((CaseMakerDetail x) => x.User.Id == userId && x.StartDate <= curr && x.EndDate >= curr && x.Cases.Count() < x.Count).Distinct().ToList();
		int certificationId = ((temp.CourseId != 0) ? courseRepository.Find(temp.CourseId).CertificationId : 0);
		List<CaseMakerDetail> caseMakerDetails_2 = caseMakerDetails_1.Where((CaseMakerDetail x) => (temp.CertificationId == 0 || x.CaseMaking.Course.CertificationId == temp.CertificationId) && (temp.CourseId == 0 || x.CaseMaking.CourseId == temp.CourseId) && (temp.CaseRoleId == 0 || x.CaseMaking.CaseRoleId == temp.CaseRoleId) && (temp.CaseTypeId == 0 || x.CaseMaking.CaseTypeId == temp.CaseTypeId)).ToList();
		CreateViewModel data = new CreateViewModel
		{
			CaseRoles = (from x in (from x in caseMakerDetails_1.Where((CaseMakerDetail x) => (temp.CertificationId == 0 || x.CaseMaking.Course.CertificationId == temp.CertificationId) && (temp.CourseId == 0 || x.CaseMaking.CourseId == temp.CourseId) && (temp.CaseTypeId == 0 || x.CaseMaking.CaseTypeId == temp.CaseTypeId)).ToList()
									select x.CaseMaking.CaseRole).Distinct()
						 select new CaseRole
						 {
							 Id = x.Id,
							 Name = x.Name
						 }).ToList(),
			CaseTypes = (from x in (from x in caseMakerDetails_1.Where((CaseMakerDetail x) => (temp.CertificationId == 0 || x.CaseMaking.Course.CertificationId == temp.CertificationId) && (temp.CourseId == 0 || x.CaseMaking.CourseId == temp.CourseId) && (temp.CaseRoleId == 0 || x.CaseMaking.CaseRoleId == temp.CaseRoleId)).ToList()
									select x.CaseMaking.CaseType).Distinct()
						 select new CaseType
						 {
							 Id = x.Id,
							 Name = x.Name
						 }).ToList(),
			Certifications = (from x in (from x in caseMakerDetails_1.Where((CaseMakerDetail x) => (temp.CourseId == 0 || x.CaseMaking.CourseId == temp.CourseId) && (temp.CaseRoleId == 0 || x.CaseMaking.CaseRoleId == temp.CaseRoleId) && (temp.CaseTypeId == 0 || x.CaseMaking.CaseTypeId == temp.CaseTypeId)).ToList()
										 select x.CaseMaking.Course.Certification).Distinct()
							  select new Certification
							  {
								  Id = x.Id,
								  Name = x.Name
							  }).ToList(),
			Courses = (from x in (from x in caseMakerDetails_1.Where((CaseMakerDetail x) => (temp.CertificationId == 0 || x.CaseMaking.Course.CertificationId == temp.CertificationId) && (temp.CaseRoleId == 0 || x.CaseMaking.CaseRoleId == temp.CaseRoleId) && (temp.CaseTypeId == 0 || x.CaseMaking.CaseTypeId == temp.CaseTypeId)).ToList()
								  select x.CaseMaking.Course).Distinct()
					   select new Course
					   {
						   Id = x.Id,
						   Name = x.Name
					   }).ToList(),
			CaseDifficulties = (from x in caseDifficultyRepository.Get()
								select new CaseDifficulty
								{
									Id = x.Id,
									Name = x.Name
								}).ToList(),
			HasTask = (caseMakerDetails_2.Count() > 0)
		};
		return ResponseJson("success", JsonSerialize(data));
	}

	[AuthorizeUser(Type = "Tutor")]
	public ActionResult Revision(int id)
	{
		base.Session[Key.REVISION_CASE_ID] = id;
		return RedirectToAction("Edit");
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Admin")]
	public ActionResult GetCaseAdmin(int id)
	{
		return GetCaseAdminTutor(id);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Tutor")]
	public ActionResult GetCaseTutor(int id)
	{
		return GetCaseAdminTutor(id);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Admin|Tutor")]
	public ActionResult GetCaseAdminTutor(int id)
	{
		List<Case> cases = caseRepository.Get((Case y) => y.Id == id).ToList();
		var c = cases.Select((Case x) => new
		{
			Id = x.Id,
			Question = HttpUtility.HtmlDecode(x.Question),
			Answer = HttpUtility.HtmlDecode(x.Answer),
			AnswerImage = x.AnswerImage,
			CaseChoiceId = x.CaseChoiceId,
			Reference = x.Reference,
			Image = x.Image,
			Group = ((x.Case2 == null) ? null : (x.Case2.CaseMakerDetail.CaseMaking.Course.Name + " - " + x.Case2.Id)),
			CaseType = x.CaseMakerDetail.CaseMaking.CaseType.Name,
			SubMateri = x.SyllabusSubMaterial.Name,
			Silabus = x.SyllabusSubMaterial.Syllabu.Name,
			Materi = x.SyllabusSubMaterial.Syllabu.Material,
			LevelPemahaman = x.SyllabusSubMaterial.Syllabu.UnderstandingLevel.Name,
			Kesulitan = x.CaseDifficulty.Name,
			Review = ((x.CaseReviews.Count() > 0) ? HttpUtility.HtmlDecode(x.CaseReviews.OrderBy((CaseReview y) => y.ReviewDate).LastOrDefault().Review) : ""),
			Status = ((x.CaseReviews.Count() > 0) ? x.CaseReviews.OrderBy((CaseReview y) => y.ReviewDate).LastOrDefault().Status : (-5))
		}).FirstOrDefault();
		var t = cases.FirstOrDefault().CaseChoices.Select((CaseChoice x) => new
		{
			Id = x.Id,
			Answer = HttpUtility.HtmlDecode(x.Answer),
			AnswerImage = x.AnswerImage
		}).ToList();
		var temp = new
		{
			Case = c,
			Choices = t
		};
		return ResponseJson("success", JsonSerialize(temp));
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Tutor")]
	public ActionResult GetCaseForEdit(int id)
	{
		List<Case> cases = caseRepository.Get((Case y) => y.Id == id).ToList();
		var c = cases.Select((Case x) => new
		{
			Id = x.Id,
			Question = HttpUtility.HtmlDecode(x.Question),
			Answer = HttpUtility.HtmlDecode(x.Answer),
			CaseChoiceId = x.CaseChoiceId,
			Reference = x.Reference,
			Image = x.Image,
			AnswerImage = x.AnswerImage,
			CaseType = x.CaseMakerDetail.CaseMaking.CaseType.Name,
			SubMateri = x.SyllabusSubMaterial.Id,
			Silabus = x.SyllabusSubMaterial.Syllabu.Id,
			Materi = x.SyllabusSubMaterial.Syllabu.Material,
			LevelPemahaman = x.SyllabusSubMaterial.Syllabu.UnderstandingLevel.Name,
			Kesulitan = x.CaseDifficulty.Id,
			Group = x.GroupId,
			Review = ((x.CaseReviews.Count() > 0) ? HttpUtility.HtmlDecode(x.CaseReviews.OrderBy((CaseReview y) => y.ReviewDate).LastOrDefault().Review) : ""),
			Status = ((x.CaseReviews.Count() > 0) ? x.CaseReviews.OrderBy((CaseReview y) => y.ReviewDate).LastOrDefault().Status : (-5)),
			Notes = ((x.CaseHistories.Count() > 0) ? x.CaseHistories.OrderBy((CaseHistory y) => y.Id).LastOrDefault().Notes : "")
		}).FirstOrDefault();
		var s = cases.FirstOrDefault().CaseMakerDetail.CaseMaking.Course.Syllabus.Select((Syllabu x) => new { x.Id, x.Name }).ToList();
		var t = cases.FirstOrDefault().CaseChoices.Select((CaseChoice x) => new
		{
			Id = x.Id,
			Answer = HttpUtility.HtmlDecode(x.Answer),
			AnswerImage = x.AnswerImage
		}).ToList();
		var temp = new
		{
			Case = c,
			Choices = t,
			Syllabus = s
		};
		return ResponseJson("success", JsonSerialize(temp));
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Tutor")]
	public ActionResult GetByCertification(int id)
	{
		List<Course> temp = (from x in (from x in caseMakingRepository.GetCaseMakerDetail((CaseMakerDetail x) => x.UserId == CurrTutor().Id)
										where x.Count > x.Cases.Count()
										where x.CaseMaking.Course.CertificationId == id
										select x.CaseMaking.Course).Distinct()
							 select new Course
							 {
								 Id = x.Id,
								 Name = x.Name
							 }).ToList();
		return ResponseJson("success", JsonSerialize(temp));
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Tutor")]
	public ActionResult GetByCourse(int id)
	{
		List<CaseRole> temp = (from x in (from x in caseMakingRepository.GetCaseMakerDetail((CaseMakerDetail x) => x.UserId == CurrTutor().Id)
										  where x.Count > x.Cases.Count()
										  where x.CaseMaking.CourseId == id
										  select x.CaseMaking.CaseRole).Distinct()
							   select new CaseRole
							   {
								   Id = x.Id,
								   Name = x.Name
							   }).ToList();
		return ResponseJson("success", JsonSerialize(temp));
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Tutor")]
	public ActionResult GetByCaseRole(int id, int roleId)
	{
		List<CaseType> temp = (from x in (from x in caseMakingRepository.GetCaseMakerDetail((CaseMakerDetail x) => x.Id == CurrTutor().Id)
										  where x.Count > x.Cases.Count()
										  where x.CaseMaking.CourseId == id
										  where x.CaseMaking.CaseRoleId == roleId
										  select x.CaseMaking.CaseType).Distinct()
							   select new CaseType
							   {
								   Id = x.Id,
								   Name = x.Name
							   }).ToList();
		return ResponseJson("success", JsonSerialize(temp));
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Tutor")]
	public ActionResult GetByCaseMakerDetail(int id)
	{
		List<Case> cases = (from x in caseMakingRepository.GetCaseMakerDetail((CaseMakerDetail x) => x.Id == id).FirstOrDefault().Cases
							where x.CaseReviews.Count() <= 0 || (x.CaseStatus() != Enums.CaseStatusDesc.Diterima.ToString() && x.CaseReviews.Count() > 0 && x.CaseReviews.LastOrDefault().ReviewDate.Date.AddDays(14.0) >= DateTime.Now.Date)
							select new Case
							{
								Id = x.Id
							} into x
							orderby x.Id
							select x).ToList();
		return ResponseJson("success", JsonSerialize(cases));
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Tutor")]
	public ActionResult GetCaseGroup(int CourseId = 0, int CaseRoleId = 0, int CaseTypeId = 0, int CaseDifficultyId = 0)
	{
		var cases = from x in caseRepository.Get((Case x) => x.CaseMakerDetail.CaseMaking.CourseId == CourseId && x.CaseMakerDetail.CaseMaking.CaseRoleId == CaseRoleId && x.CaseMakerDetail.CaseMaking.CaseTypeId == CaseTypeId && x.CaseDifficultyId == CaseDifficultyId)
					select new
					{
						Id = x.Id,
						Name = x.CaseMakerDetail.CaseMaking.Course.Name + " - " + x.Id
					};
		return ResponseJson("select", JsonSerialize(cases));
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Tutor")]
	public ActionResult GetCaseGroupForEdit(int CaseId, int CaseDifficultyId = 0)
	{
		Case c = caseRepository.Find(CaseId);
		int CourseId = c.CaseMakerDetail.CaseMaking.CourseId;
		int CaseRoleId = c.CaseMakerDetail.CaseMaking.CaseRoleId;
		int CaseTypeId = c.CaseMakerDetail.CaseMaking.CaseTypeId;
		CaseDifficultyId = ((CaseDifficultyId == 0) ? c.CaseDifficultyId : CaseDifficultyId);
		var cases = from x in caseRepository.Get((Case x) => x.CaseMakerDetail.CaseMaking.CourseId == CourseId && x.CaseMakerDetail.CaseMaking.CaseRoleId == CaseRoleId && x.CaseMakerDetail.CaseMaking.CaseTypeId == CaseTypeId && x.CaseDifficultyId == CaseDifficultyId && x.Id != CaseId)
					select new
					{
						Id = x.Id,
						Name = x.CaseMakerDetail.CaseMaking.Course.Name + " - " + x.Id
					};
		return ResponseJson("select", JsonSerialize(cases));
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Tutor")]
	public void DeleteImageAdmin(int id)
	{
		DeleteImageTutorAdmin(id);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Admin")]
	public void DeleteImage(int id)
	{
		DeleteImageTutorAdmin(id);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Tutor|Admin")]
	public void DeleteImageTutorAdmin(int id)
	{
		if (id < 0)
		{
			base.Session["TEMP_PHOTO"] = null;
		}
		else
		{
			base.Session["DELETE_PHOTO"] = true;
		}
	}

	[AuthorizeUser(Type = "Admin")]
	public ActionResult Expire()
	{
		if (base.Session[Key.CASE_EXPIRE_SETTING_IDS] != null)
		{
			Dictionary<string, bool> Ids = (Dictionary<string, bool>)base.Session[Key.CASE_EXPIRE_SETTING_IDS];
			var temp = (from x in Ids
						where x.Value
						select new
						{
							CourseId = int.Parse(x.Key.ToString().Split('#').ElementAt(0)),
							CaseRoleId = int.Parse(x.Key.ToString().Split('#').ElementAt(1)),
							CaseTypeId = (short)int.Parse(x.Key.ToString().Split('#').ElementAt(2)),
							CaseDifficultyId = (short)int.Parse(x.Key.ToString().Split('#').ElementAt(3))
						}).Distinct().ToList();
			ExpireViewModel viewModel = new ExpireViewModel
			{
				CaseHeaders = new List<CaseMaking>(),
				Cases = new List<List<Case>>()
			};
			foreach (var item in temp)
			{
				CaseMaking cm = new CaseMaking
				{
					CaseRoleId = item.CaseRoleId,
					CaseTypeId = item.CaseTypeId,
					CourseId = item.CourseId
				};
				cm.Course = courseRepository.Find(item.CourseId);
				cm.CaseRole = caseRoleRepository.Find(item.CaseRoleId);
				cm.CaseType = caseTypeRepository.Find(item.CaseTypeId);
				cm.CaseMakerDetails = caseMakingRepository.GetCaseMakerDetail((CaseMakerDetail x) => x.CaseMaking.CourseId == item.CourseId && x.CaseMaking.CaseTypeId == item.CaseTypeId && x.CaseMaking.CaseRoleId == item.CaseRoleId).ToList();
				List<Case> cases = (from x in cm.CaseMakerDetails.SelectMany((CaseMakerDetail x) => x.Cases)
									where x.CaseDifficultyId == item.CaseDifficultyId && x.CaseReviews.Count() > 0 && x.CaseStatus() == Enums.CaseStatusDesc.Diterima.ToString()
									select x).ToList();
				viewModel.Cases.Add(cases);
				viewModel.CaseHeaders.Add(cm);
			}
			return View(viewModel);
		}
		return RedirectToAction("Index");
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Admin")]
	public ActionResult Expire(Case[] Cases)
	{
		foreach (Case cs in Cases)
		{
			Case currentCase = caseRepository.Find(cs.Id);
			if (cs.EfectiveStartDate.HasValue)
			{
				currentCase.EfectiveStartDate = cs.EfectiveStartDate;
				currentCase.EfectiveEndDate = cs.EfectiveEndDate;
				if (cs.ExpiredDate.HasValue && cs.Duration.HasValue)
				{
					currentCase.ExpiredDate = cs.ExpiredDate;
					currentCase.Duration = cs.Duration;
				}
			}
			else
			{
				currentCase.ExpiredDate = cs.ExpiredDate;
				currentCase.Duration = cs.Duration;
			}
			caseRepository.Update(currentCase);
		}
		return ResponseJson("successAndRedirect", "Pengaturan kadaluarsa soal telah disimpan", base.Url.Action("Index"));
	}
}
