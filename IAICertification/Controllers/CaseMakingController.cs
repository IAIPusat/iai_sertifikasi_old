// IAICertification, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null
// IAICertification.Controllers.CaseMakingController
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Controllers;
using IAICertification.Extensions;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.CaseMaking;

public class CaseMakingController : BaseController
{
	private CaseMakingRepository caseMakingRepository;

	private CertificationRepository certificationRepository;

	private CaseTypeRepository caseTypeRepository;

	private CaseRoleRepository caseRoleRepository;

	private UserRepository userRepository;

	private EmailRepository emailRepository;

	private NotificationRepository notificationRepository;

	private CourseRepository courseRepository;

	public CaseMakingController()
	{
		caseMakingRepository = CaseMakingRepository.GetInstance();
		certificationRepository = CertificationRepository.GetInstance();
		caseTypeRepository = CaseTypeRepository.GetInstance();
		caseRoleRepository = CaseRoleRepository.GetInstance();
		userRepository = UserRepository.GetInstance();
		emailRepository = EmailRepository.GetInstance();
		notificationRepository = NotificationRepository.GetInstance();
		courseRepository = CourseRepository.GetInstance();
	}

	[AuthorizeUser]
	public User CurrUser()
	{
		if (base.Session[Key.LOGIN_TYPE].ToString() == Key.TUTOR)
		{
			return (User)base.Session[Key.TUTOR];
		}
		return (User)base.Session[Key.REVIEWER];
	}

	[AuthorizeUser(Type = "Admin")]
	public User CurrAdmin()
	{
		return (User)base.Session[Key.ADMIN];
	}

	[AuthorizeUser(Type = "Tutor")]
	public ActionResult CaseMaking()
	{
		int user_id = CurrUser().Id;
		CaseMakingViewModel caseMakingViewModel = new CaseMakingViewModel();
		caseMakingViewModel.CaseMakerDetails = (from x in caseMakingRepository.GetCaseMakerDetail((CaseMakerDetail x) => x.UserId == user_id)
												orderby x.Id descending
												select x).ToList();
		CaseMakingViewModel data = caseMakingViewModel;
		return View(data);
	}

	[AuthorizeUser(Type = "Tutor")]
	public ActionResult CaseMakingDetail(int id)
	{
		CaseMakerDetail temp = caseMakingRepository.GetCaseMakerDetail((CaseMakerDetail x) => x.Id == id).FirstOrDefault();
		CaseMakingDetailViewModel data = new CaseMakingDetailViewModel
		{
			CaseMakerDetail = temp
		};
		return View(data);
	}

	[AuthorizeUser(Type = "Reviewer")]
	public ActionResult CaseReview()
	{
		int user_id = CurrUser().Id;
		List<CaseReviewerDetail> reviews = (from x in caseMakingRepository.GetCaseReviewerDetail((CaseReviewerDetail x) => x.UserId == user_id)
											orderby x.Id descending
											select x).ToList();
		CaseReviewViewModel data = new CaseReviewViewModel
		{
			reviewerDetails = reviews
		};
		return View(data);
	}

	[AuthorizeUser(Type = "Reviewer")]
	public ActionResult CaseReviewDetail(int id)
	{
		CaseReviewerDetail review = caseMakingRepository.GetCaseReviewerDetail((CaseReviewerDetail x) => x.Id == id).FirstOrDefault();
		CaseReviewDetailViewModel caseReviewDetailViewModel = new CaseReviewDetailViewModel();
		caseReviewDetailViewModel.reviewerDetail = review;
		caseReviewDetailViewModel.Skip = caseMakingRepository.GetCaseReviewerDetail((CaseReviewerDetail x) => x.Id < id && x.CaseMakingId == review.CaseMakingId).Sum((CaseReviewerDetail x) => x.Count);
		CaseReviewDetailViewModel data = caseReviewDetailViewModel;
		return View(data);
	}

	[AuthorizeUser(Type = "Admin")]
	public ActionResult Tracking()
	{
		TrackingViewModel data = new TrackingViewModel
		{
			Certifications = certificationRepository.Get(),
			CaseRoles = caseRoleRepository.Get(),
			CaseTypes = caseTypeRepository.Get(),
			Courses = new List<Course>(),
			Statuses = new Dictionary<int, string>
			{
				{
					1,
					Enums.TrackingStatus.Selesai.ToString()
				},
				{
					2,
					Enums.TrackingStatus.Belum_Selesai.ToString().Replace("_", "")
				}
			}
		};
		if (base.Session[Key.CASE_MAKER_DETAIL] != null)
		{
			data.CaseMakerDetails = (List<CaseMakerDetail>)base.Session[Key.CASE_MAKER_DETAIL];
			base.Session[Key.CASE_MAKER_DETAIL] = null;
			if (base.Session[Key.CASE_MAKER_DETAIL_SEARCH] != null)
			{
				TrackingPostViewModel temp = (TrackingPostViewModel)base.Session[Key.CASE_MAKER_DETAIL_SEARCH];
				base.TempData["Certification"] = temp.CertificationId;
				base.TempData["Course"] = temp.CourseId;
				base.TempData["CaseRole"] = temp.CaseRoleId;
				base.TempData["CaseType"] = temp.CaseTypeId;
				base.TempData["Status"] = temp.StatusId;
				base.TempData["StartDate"] = (temp.StartDate.HasValue ? temp.StartDate.Value.ToString("dd MMMM yyyy") : "");
				base.TempData["EndDate"] = (temp.EndDate.HasValue ? temp.EndDate.Value.ToString("dd MMMM yyyy") : "");
				base.Session[Key.CASE_MAKER_DETAIL_SEARCH] = null;
			}
		}
		return View(data);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Admin")]
	public ActionResult Tracking(TrackingPostViewModel temp)
	{
		base.Session[Key.CASE_MAKER_DETAIL] = caseMakingRepository.GetCaseMakerDetail((CaseMakerDetail x) => ((temp.CertificationId == 0) ? true : (x.CaseMaking.Course.CertificationId == temp.CertificationId)) && ((temp.CourseId == 0) ? true : (x.CaseMaking.CourseId == temp.CourseId)) && ((temp.CaseRoleId == 0) ? true : (x.CaseMaking.CaseRoleId == temp.CaseRoleId)) && ((temp.CaseTypeId == 0) ? true : (x.CaseMaking.CaseTypeId == temp.CaseTypeId)) && ((temp.StatusId == 0) ? true : ((temp.StatusId == 1) ? (x.Cases.Count() >= x.Count) : (x.Cases.Count() < x.Count))) && ((temp.StartDate == null) ? true : (x.StartDate >= temp.StartDate)) && ((temp.EndDate == null) ? true : (x.EndDate <= temp.EndDate))).Distinct().ToList();
		base.Session[Key.CASE_MAKER_DETAIL_SEARCH] = temp;
		return RedirectToAction("Tracking");
	}

	[AuthorizeUser(Type = "Admin")]
	public ActionResult ReviewTracking()
	{
		TrackingViewModel data = new TrackingViewModel
		{
			Certifications = certificationRepository.Get(),
			CaseRoles = caseRoleRepository.Get(),
			CaseTypes = caseTypeRepository.Get(),
			Courses = new List<Course>(),
			Statuses = new Dictionary<int, string>
			{
				{
					1,
					Enums.TrackingStatus.Selesai.ToString()
				},
				{
					2,
					Enums.TrackingStatus.Belum_Selesai.ToString().Replace("_", "")
				}
			}
		};
		if (base.Session[Key.CASE_REVIEWER_DETAIL] != null)
		{
			data.CaseReviewerDetails = (List<CaseReviewerDetail>)base.Session[Key.CASE_REVIEWER_DETAIL];
			base.Session[Key.CASE_REVIEWER_DETAIL] = null;
			if (base.Session[Key.CASE_REVIEWER_DETAIL_SEARCH] != null)
			{
				TrackingPostViewModel temp = (TrackingPostViewModel)base.Session[Key.CASE_REVIEWER_DETAIL_SEARCH];
				base.TempData["Certification"] = temp.CertificationId;
				base.TempData["Course"] = temp.CourseId;
				base.TempData["CaseRole"] = temp.CaseRoleId;
				base.TempData["CaseType"] = temp.CaseTypeId;
				base.TempData["Status"] = temp.StatusId;
				base.TempData["StartDate"] = (temp.StartDate.HasValue ? temp.StartDate.Value.ToString("dd MMMM yyyy") : "");
				base.TempData["EndDate"] = (temp.EndDate.HasValue ? temp.EndDate.Value.ToString("dd MMMM yyyy") : "");
				base.Session[Key.CASE_REVIEWER_DETAIL_SEARCH] = null;
			}
		}
		return View(data);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Admin")]
	public ActionResult ReviewTracking(TrackingPostViewModel temp)
	{
		base.Session[Key.CASE_REVIEWER_DETAIL] = caseMakingRepository.GetCaseReviewerDetail((CaseReviewerDetail x) => ((temp.CertificationId == 0) ? true : (x.CaseMaking.Course.CertificationId == temp.CertificationId)) && ((temp.CourseId == 0) ? true : (x.CaseMaking.CourseId == temp.CourseId)) && ((temp.CaseRoleId == 0) ? true : (x.CaseMaking.CaseRoleId == temp.CaseRoleId)) && ((temp.CaseTypeId == 0) ? true : (x.CaseMaking.CaseTypeId == temp.CaseTypeId)) && ((temp.StatusId == 0) ? true : ((temp.StatusId == 1) ? (x.CaseReviews.Select((CaseReview z) => z.CaseId).Distinct().Count() >= x.Count) : (x.CaseReviews.Select((CaseReview z) => z.CaseId).Distinct().Count() < x.Count))) && ((temp.StartDate == null) ? true : (x.StartDate >= temp.StartDate)) && ((temp.EndDate == null) ? true : (x.EndDate <= temp.EndDate))).Distinct().ToList();
		base.Session[Key.CASE_REVIEWER_DETAIL_SEARCH] = temp;
		return RedirectToAction("ReviewTracking");
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Admin")]
	public ActionResult Email(int id, string type)
	{
		Email email = emailRepository.Find((type == "casemaking") ? 2 : 3).Clone();
		string[] data = new string[10];
		if (type == "casemaking")
		{
			CaseMakerDetail detail2 = caseMakingRepository.GetCaseMakerDetail(id);
			data[0] = detail2.CaseMaking.Course.Certification.Name;
			data[1] = detail2.CaseMaking.Course.Name;
			data[2] = detail2.CaseMaking.CaseType.Name;
			data[3] = detail2.CaseMaking.CaseRole.Name;
			data[4] = detail2.StartDate.ToString("dd MMMM yyyy");
			data[5] = detail2.EndDate.ToString("dd MMMM yyyy");
			data[6] = detail2.User.EmailIAI;
			data[7] = detail2.User.Email;
		}
		else
		{
			CaseReviewerDetail detail = caseMakingRepository.GetCaseReviewerDetail(id);
			data[0] = detail.CaseMaking.Course.Certification.Name;
			data[1] = detail.CaseMaking.Course.Name;
			data[2] = detail.CaseMaking.CaseType.Name;
			data[3] = detail.CaseMaking.CaseRole.Name;
			data[4] = detail.StartDate.ToString("dd MMMM yyyy");
			data[5] = detail.EndDate.ToString("dd MMMM yyyy");
			data[6] = detail.User.EmailIAI;
			data[7] = detail.User.Email;
		}
		email.Content = email.Content.Replace("{SERTIFIKASI}", data[0]).Replace("{SUBJEKUJIAN}", data[1]).Replace("{JENISSOAL}", data[2])
			.Replace("{TIPESOAL}", data[3])
			.Replace("{TANGGALMULAI}", data[4])
			.Replace("{TANGGALAKHIR}", data[5]);
		email.Content = HttpUtility.HtmlDecode(email.Content);
		email.Send(data[6]);
		email.Send(data[7]);
		return ResponseJson("success", "Email telah dikirim");
	}

	[AuthorizeUser(Type = "Admin")]
	public ActionResult Index()
	{
		IndexViewModel data = new IndexViewModel
		{
			CaseMakings = new List<CaseMaking>()
		};
		return View(data);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Admin")]
	public ActionResult Data(int draw = 1, int start = 0, int length = 10)
	{
		var db = DatabaseRepository.GetInstance();
		IQueryable<CaseMaking> caseMakingQuery = db.CaseMakings.AsNoTracking();
		int recordsTotal = caseMakingQuery.Count();
		string search = (Request.Form["search[value]"] ?? string.Empty).Trim();
		if (!string.IsNullOrEmpty(search))
		{
			caseMakingQuery = caseMakingQuery.Where(x => x.Course.Certification.Name.Contains(search) || x.Course.Name.Contains(search)
				|| x.CaseRole.Name.Contains(search) || x.CaseType.Name.Contains(search)
				|| x.CaseMakerDetails.Any(y => y.User.Username.Contains(search))
				|| x.CaseReviewerDetails.Any(y => y.User.Username.Contains(search)));
		}
		int recordsFiltered = caseMakingQuery.Count();
		var query = caseMakingQuery.Select(x => new
		{
			Id = x.Id,
			Certification = x.Course.Certification.Name,
			Course = x.Course.Name,
			CaseRole = x.CaseRole.Name,
			CaseType = x.CaseType.Name,
			Count = x.CaseMakerDetails.Select(y => (int?)y.Count).Sum() ?? 0
		});
		bool descending = string.Equals(Request.Form["order[0][dir]"], "desc", StringComparison.OrdinalIgnoreCase);
		switch (Request.Form["order[0][column]"])
		{
			case "1": query = descending ? query.OrderByDescending(x => x.Certification) : query.OrderBy(x => x.Certification); break;
			case "2": query = descending ? query.OrderByDescending(x => x.Course) : query.OrderBy(x => x.Course); break;
			case "3": query = descending ? query.OrderByDescending(x => x.CaseRole) : query.OrderBy(x => x.CaseRole); break;
			case "4": query = descending ? query.OrderByDescending(x => x.CaseType) : query.OrderBy(x => x.CaseType); break;
			case "5": query = descending ? query.OrderByDescending(x => x.Count) : query.OrderBy(x => x.Count); break;
			default: query = descending ? query.OrderByDescending(x => x.Id) : query.OrderBy(x => x.Id); break;
		}

		start = Math.Max(0, start);
		length = Math.Max(1, Math.Min(100, length));
		var page = query.Skip(start).Take(length).ToList();
		List<int> ids = page.Select(x => x.Id).ToList();
		var makers = db.CaseMakerDetails.AsNoTracking().Where(x => ids.Contains(x.CaseMakingId))
			.Select(x => new { x.CaseMakingId, x.User.Username }).ToList()
			.GroupBy(x => x.CaseMakingId).ToDictionary(x => x.Key, x => string.Join(", ", x.Select(y => y.Username).Distinct()));
		var reviewers = db.CaseReviewerDetails.AsNoTracking().Where(x => ids.Contains(x.CaseMakingId))
			.Select(x => new { x.CaseMakingId, x.User.Username }).ToList()
			.GroupBy(x => x.CaseMakingId).ToDictionary(x => x.Key, x => string.Join(", ", x.Select(y => y.Username).Distinct()));

		var rows = page.Select(x => new
		{
			id = x.Id,
			certification = x.Certification,
			course = x.Course,
			caseRole = x.CaseRole,
			caseType = x.CaseType,
			count = x.Count,
			makers = makers.ContainsKey(x.Id) ? makers[x.Id] : string.Empty,
			reviewers = reviewers.ContainsKey(x.Id) ? reviewers[x.Id] : string.Empty
		});
		return Json(new { draw, recordsTotal, recordsFiltered, data = rows });
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Admin")]
	public ActionResult Index(IndexViewModel data)
	{
		if (base.ModelState.IsValid && data.Ids.Where((KeyValuePair<int, bool> t) => t.Value).Count() > 0)
		{
			base.Session[Key.CASE_MAKING_IDS] = data.Ids.Where((KeyValuePair<int, bool> t) => t.Value).ToDictionary((KeyValuePair<int, bool> t) => t.Key, (KeyValuePair<int, bool> t) => t.Value);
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
			CaseRoles = caseRoleRepository.Get(),
			Tutors = userRepository.GetTutor(),
			Reviewers = userRepository.GetReviewer()
		};
		return View(data);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Admin")]
	public ActionResult Create(CaseMaking data)
	{
		Course cTemp = courseRepository.Find(data.CourseId);
		foreach (CaseReviewerDetail item2 in data.CaseReviewerDetails.ToList())
		{
			List<UserTypeDetail> detailTemp = userRepository.Find(item2.UserId).UserTypeDetails.Where((UserTypeDetail x) => x.UserType.Name.ToLower() == "reviewer" && x.CertificationId == cTemp.CertificationId && x.CaseTypeId == data.CaseTypeId && x.CaseRoleId == data.CaseRoleId).ToList();
			if (detailTemp.Count() <= 0 || item2.Count > detailTemp.FirstOrDefault().MaxReview)
			{
				return ResponseJson("error", "Terdapat reviewer yang melebihi batas maximum reviewnya");
			}
		}
		caseMakingRepository.Add(data);
		Email e = emailRepository.Find(1003).Clone().Clone();
		string content_ori = e.Content;
		string content = e.Content;
		foreach (CaseMakerDetail item3 in data.CaseMakerDetails.ToList())
		{
			content = content_ori;
			string caseRole2 = caseRoleRepository.Find(data.CaseRoleId).Name.ToLower();
			string caseType2 = caseTypeRepository.Find(data.CaseTypeId).Name.ToLower();
			Course course2 = courseRepository.Find(data.CourseId);
			content = content.Replace("{TIPESOAL}", caseRole2);
			content = content.Replace("{JENISSOAL}", caseType2);
			content = content.Replace("{SERTIFIKASI}", course2.Certification.Name.ToLower());
			content = content.Replace("{SUBJEKUJIAN}", course2.Name.ToLower());
			content = content.Replace("{JUMLAHSOAL}", item3.Count.ToString());
			content = content.Replace("{TANGGALMULAI}", item3.StartDate.ToString("dd MMMM yyyy"));
			content = content.Replace("{TANGGALAKHIR}", item3.EndDate.ToString("dd MMMM yyyy"));
			content = content.Replace("{NOTES}", item3.Notes);
			Notification j = new Notification
			{
				From = CurrAdmin().Id.ToString(),
				To = item3.UserId.ToString(),
				Subject = "Jadwal Pembuatan Soal",
				SendOn = DateTime.Now,
				Content = content
			};
			notificationRepository.Add(j);
			item3.User = userRepository.Find(item3.UserId);
			e.Content = content;
			SendEmail(item3.User.Email, e);
			SendEmail(item3.User.EmailIAI, e);
		}
		e = emailRepository.Find(1004).Clone();
		content_ori = e.Content;
		content = e.Content;
		foreach (CaseReviewerDetail item in data.CaseReviewerDetails.ToList())
		{
			content = content_ori;
			string caseRole = caseRoleRepository.Find(data.CaseRoleId).Name.ToLower();
			string caseType = caseTypeRepository.Find(data.CaseTypeId).Name.ToLower();
			Course course = courseRepository.Find(data.CourseId);
			content = content.Replace("{TIPESOAL}", caseRole);
			content = content.Replace("{JENISSOAL}", caseType);
			content = content.Replace("{SERTIFIKASI}", course.Certification.Name.ToLower());
			content = content.Replace("{SUBJEKUJIAN}", course.Name.ToLower());
			content = content.Replace("{JUMLAHSOAL}", item.Count.ToString());
			content = content.Replace("{TANGGALMULAI}", item.StartDate.ToString("dd MMMM yyyy"));
			content = content.Replace("{TANGGALAKHIR}", item.EndDate.ToString("dd MMMM yyyy"));
			content = content.Replace("{NOTES}", item.Notes);
			Notification i = new Notification
			{
				From = CurrAdmin().Id.ToString(),
				To = item.UserId.ToString(),
				Subject = "Jadwal Review Soal",
				SendOn = DateTime.Now,
				Content = content
			};
			notificationRepository.Add(i);
			item.User = userRepository.Find(item.UserId);
			e.Content = content;
			SendEmail(item.User.Email, e);
			SendEmail(item.User.EmailIAI, e);
		}
		return ResponseJson("successAndRedirect", "Pengaturan pembuat soal dan reviewer telah disimpan", base.Url.Action("Index"));
	}

	[AuthorizeUser(Type = "Admin")]
	public void SendEmail(string to, Email e)
	{
		if (to != null && to != "")
		{
			e.Send(to);
		}
	}

	[AuthorizeUser(Type = "Admin")]
	public ActionResult Edit()
	{
		if (base.Session[Key.CASE_MAKING_IDS] != null)
		{
			Dictionary<int, bool> ids = (Dictionary<int, bool>)base.Session[Key.CASE_MAKING_IDS];
			EditViewModel data = new EditViewModel
			{
				CaseMakings = caseMakingRepository.Get(ids.Select((KeyValuePair<int, bool> x) => x.Key).ToList()),
				Certifications = certificationRepository.Get(),
				CaseTypes = caseTypeRepository.Get(),
				CaseRoles = caseRoleRepository.Get(),
				Tutors = userRepository.GetTutor(),
				Reviewers = userRepository.GetReviewer()
			};
			return View(data);
		}
		return RedirectToAction("Index");
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Admin")]
	public ActionResult Edit(CaseMaking data)
	{
		foreach (CaseReviewerDetail item3 in data.CaseReviewerDetails.ToList())
		{
			if (item3.Count > userRepository.Find(item3.UserId).UserTypeDetails.Where((UserTypeDetail x) => x.UserType.Name.ToLower() == "reviewer").FirstOrDefault().MaxReview)
			{
				return ResponseJson("error", "Terdapat reviewer yang melebihi batas maximum reviewnya");
			}
		}
		CaseMaking temp = caseMakingRepository.Find(data.Id);
		temp.CaseRoleId = data.CaseRoleId;
		temp.CaseTypeId = data.CaseTypeId;
		temp.CourseId = data.CourseId;
		foreach (CaseMakerDetail item5 in temp.CaseMakerDetails.ToList())
		{
			if (data.CaseMakerDetails.Where((CaseMakerDetail x) => x.Id == item5.Id).Count() <= 0)
			{
				caseMakingRepository.RemoveCaseMakerDetail(item5);
				continue;
			}
			CaseMakerDetail detail2 = data.CaseMakerDetails.Where((CaseMakerDetail x) => x.Id == item5.Id).FirstOrDefault();
			item5.UserId = detail2.UserId;
			item5.Count = detail2.Count;
			item5.StartDate = detail2.StartDate;
			item5.EndDate = detail2.EndDate;
			item5.Notes = detail2.Notes;
		}
		foreach (CaseMakerDetail item4 in data.CaseMakerDetails.ToList())
		{
			if (temp.CaseMakerDetails.Where((CaseMakerDetail x) => x.Id == item4.Id).Count() <= 0)
			{
				temp.CaseMakerDetails.Add(item4);
			}
		}
		foreach (CaseReviewerDetail item2 in temp.CaseReviewerDetails.ToList())
		{
			if (data.CaseReviewerDetails.Where((CaseReviewerDetail x) => x.Id == item2.Id).Count() <= 0)
			{
				caseMakingRepository.RemoveCaseReviewerDetail(item2);
				continue;
			}
			CaseReviewerDetail detail = data.CaseReviewerDetails.Where((CaseReviewerDetail x) => x.Id == item2.Id).FirstOrDefault();
			item2.UserId = detail.UserId;
			item2.Count = detail.Count;
			item2.StartDate = detail.StartDate;
			item2.EndDate = detail.EndDate;
			item2.Notes = detail.Notes;
		}
		foreach (CaseReviewerDetail item in data.CaseReviewerDetails.ToList())
		{
			if (temp.CaseReviewerDetails.Where((CaseReviewerDetail x) => x.Id == item.Id).Count() <= 0)
			{
				temp.CaseReviewerDetails.Add(item);
			}
		}
		caseMakingRepository.Update(temp);
		return ResponseJson("successAndRedirect", "Pengaturan pembuat soal dan reviewer telah diubah", base.Url.Action("Index"));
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
				CaseMaking cm = caseMakingRepository.Find(item.Key);
				foreach (CaseMakerDetail cmd in cm.CaseMakerDetails.ToList())
				{
					caseMakingRepository.RemoveCaseMakerDetail(cmd);
				}
				foreach (CaseReviewerDetail crd in cm.CaseReviewerDetails.ToList())
				{
					caseMakingRepository.RemoveCaseReviewerDetail(crd);
				}
				caseMakingRepository.Delete(cm);
			}
		}
		return ResponseJson("successAndRedirect", "Pengaturan pembuat soal dan reviewer telah dihapus", base.Url.Action("Index"));
	}
}
