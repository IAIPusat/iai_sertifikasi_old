using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Extensions;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.Reviewer;
using IAICertification.WebServices;

namespace IAICertification.Controllers
{
	public class ReviewerController : UserController
	{
		private UserRepository userRepository;

		private UserRoleRepository userRoleRepository;

		private CaseTypeRepository caseTypeRepository;

		private CaseRoleRepository caseRoleRepository;

		private CertificationRepository certificationRepository;

		private EmailRepository emailRepository;

		private ProvinceWebService provinceWebService;

		private CityWebService cityWebService;

		public ReviewerController()
		{
			userRepository = UserRepository.GetInstance();
			userRoleRepository = UserRoleRepository.GetInstance();
			caseTypeRepository = CaseTypeRepository.GetInstance();
			caseRoleRepository = CaseRoleRepository.GetInstance();
			certificationRepository = CertificationRepository.GetInstance();
			emailRepository = EmailRepository.GetInstance();
			provinceWebService = ProvinceWebService.GetInstance();
			cityWebService = CityWebService.GetInstance();
		}

		public ActionResult Reviewer()
		{
			return RedirectToAction("Reviewer", "Auth");
		}

		[AuthorizeUser(Type = "Admin")]
		public ActionResult Index()
		{
			IndexViewModel data = new IndexViewModel
			{
				Users = userRepository.GetReviewer()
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
				base.Session[Key.TUTOR_IDS] = data.Ids.Where((KeyValuePair<int, bool> t) => t.Value).ToDictionary((KeyValuePair<int, bool> t) => t.Key, (KeyValuePair<int, bool> t) => t.Value);
				return ResponseJson("redirect", base.Url.Action("Edit"));
			}
			return ResponseJson("redirect", base.Url.Action("Index"));
		}

		[AuthorizeUser(Type = "Admin")]
		public async Task<ActionResult> Create()
		{
			CreateViewModel createViewModel = new CreateViewModel
			{
				CaseTypes = caseTypeRepository.Get(),
				CaseRoles = caseRoleRepository.Get(),
				Certifications = certificationRepository.Get()
			};
			CreateViewModel createViewModel2 = createViewModel;
			createViewModel2.Provinces = await provinceWebService.GetProvince(base.Request);
			CreateViewModel data = createViewModel;
			base.Session["TEMP_PHOTO"] = null;
			return View(data);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult Create(CreatePostViewModel data)
		{
			data.User.UserRole = (from x in userRoleRepository.Get()
								  where x.Name.ToLower() == "reviewer"
								  select x).FirstOrDefault();
			data.User.ProfilePhoto = ((data.User.ProfilePhoto == null || data.User.ProfilePhoto == "") ? "" : data.User.ProfilePhoto);
			foreach (UserTypeDetail item in data.User.UserTypeDetails)
			{
				item.UserTypeId = userRoleRepository.FirstOrDefault((UserRole x) => x.Name.ToLower() == "reviewer").UserTypes.FirstOrDefault().Id;
			}
			data.User.Password = data.User.Password.ToMD5();
			userRepository.Add(data.User);
			SendEmail(data.User.EmailIAI);
			SendEmail(data.User.Email);
			base.Session[Key.RESET_PASSWORD] = null;
			base.Session["TEMP_PHOTO"] = null;
			return ResponseJson("successAndRedirect", "Reviewer telah berhasil disimpan", base.Url.Action("Index", "Reviewer"));
		}

		[AuthorizeUser(Type = "Admin")]
		public async Task<ActionResult> Edit()
		{
			if (base.Session[Key.TUTOR_IDS] != null)
			{
				int id = ((Dictionary<int, bool>)base.Session[Key.TUTOR_IDS]).FirstOrDefault().Key;
				User u = userRepository.Find(id);
				EditViewModel editViewModel = new EditViewModel
				{
					CaseTypes = caseTypeRepository.Get(),
					CaseRoles = caseRoleRepository.Get(),
					Certifications = certificationRepository.Get(),
					User = u
				};
				EditViewModel editViewModel2 = editViewModel;
				editViewModel2.Provinces = await provinceWebService.GetProvince(base.Request);
				EditViewModel editViewModel3 = editViewModel;
				editViewModel3.Cities = await cityWebService.GetCity(base.Request, int.Parse(u.Province ?? "-1"));
				EditViewModel data = editViewModel;
				base.Session["TEMP_PHOTO"] = data.User.ProfilePhoto;
				return View(data);
			}
			return RedirectToAction("Index");
		}

		[AuthorizeUser(Type = "Admin")]
		public void SendEmail(string to)
		{
			if (base.Session[Key.RESET_PASSWORD] != null)
			{
				Email email = emailRepository.Find(4).Clone();
				email.Content = email.Content.Replace("{PASSWORD}", (string)base.Session[Key.RESET_PASSWORD]);
				email.Content = HttpUtility.HtmlDecode(email.Content);
				email.Send(to);
			}
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult Edit(EditPostViewModel data)
		{
			if (data.User.Username == null || data.User.Username.Length == 0)
			{
				return RedirectToAction("Edit");
			}
			User status = userRepository.Find(data.User.Id);
			status.Username = data.User.Username;
			if (data.User.Password != null && data.User.Password != "")
			{
				status.Password = data.User.Password.ToMD5();
			}
			object a = base.Session["TEMP_PHOTO"];
			status.ProfilePhoto = ((data.User.ProfilePhoto == null || data.User.ProfilePhoto == "") ? status.ProfilePhoto : data.User.ProfilePhoto);
			status.HomeNumber = data.User.HomeNumber;
			status.EmailIAI = data.User.EmailIAI;
			status.Email = data.User.Email;
			status.Phonenumber = data.User.Phonenumber;
			status.BirthPlace = data.User.BirthPlace;
			status.BirthDate = data.User.BirthDate;
			status.BankAccountNumber = data.User.BankAccountNumber;
			status.BankName = data.User.BankName;
			status.IdentityCardNumber = data.User.IdentityCardNumber;
			status.TaxNumber = data.User.TaxNumber;
			status.Gender = data.User.Gender;
			status.Address = data.User.Address;
			status.Province = data.User.Province;
			status.City = data.User.City;
			status.District = data.User.District;
			status.Job = data.User.Job;
			userRepository.DeleteEducations(status.UserEducations.ToList());
			userRepository.DeleteCertifications(status.UserCertifications.ToList());
			userRepository.DeleteJobHistories(status.UserJobHistories.ToList());
			userRepository.DeleteTypeDetails(status.UserTypeDetails.ToList());
			foreach (UserTypeDetail item4 in data.User.UserTypeDetails)
			{
				UserTypeDetail newDetail4 = new UserTypeDetail();
				newDetail4.UserId = status.Id;
				newDetail4.UserTypeId = userRoleRepository.FirstOrDefault((UserRole x) => x.Name.ToLower() == "reviewer").UserTypes.FirstOrDefault().Id;
				newDetail4.CertificationId = item4.CertificationId;
				newDetail4.CaseRoleId = item4.CaseRoleId;
				newDetail4.CaseTypeId = item4.CaseTypeId;
				newDetail4.Cost = item4.Cost;
				newDetail4.MaxReview = item4.MaxReview;
				status.UserTypeDetails.Add(newDetail4);
			}
			foreach (UserEducation item3 in data.User.UserEducations.ToList())
			{
				UserEducation newDetail3 = new UserEducation();
				newDetail3.Name = item3.Name;
				newDetail3.Institute = item3.Institute;
				newDetail3.Period = item3.Period;
				status.UserEducations.Add(newDetail3);
			}
			foreach (UserCertification item2 in data.User.UserCertifications.ToList())
			{
				UserCertification newDetail2 = new UserCertification();
				newDetail2.Certification = item2.Certification;
				newDetail2.Date = item2.Date;
				newDetail2.SupportFilePath = item2.SupportFilePath;
				status.UserCertifications.Add(newDetail2);
			}
			foreach (UserJobHistory item in data.User.UserJobHistories.ToList())
			{
				UserJobHistory newDetail = new UserJobHistory();
				newDetail.Company = item.Company;
				newDetail.Period = item.Period;
				newDetail.Role = item.Role;
				status.UserJobHistories.Add(newDetail);
			}
			userRepository.Update(status);
			SendEmail(status.EmailIAI);
			SendEmail(status.Email);
			base.Session[Key.RESET_PASSWORD] = null;
			base.Session["TEMP_PHOTO"] = null;
			return ResponseJson("successAndRedirect", "Reviewer telah berhasil diubah", base.Url.Action("Index", "Reviewer"));
		}

		[AuthorizeUser(Type = "Reviewer")]
		public new async Task<ActionResult> Profile()
		{
			int id = ((User)base.Session[Key.REVIEWER]).Id;
			User u = userRepository.Find(id);
			EditViewModel editViewModel = new EditViewModel
			{
				CaseTypes = caseTypeRepository.Get(),
				CaseRoles = caseRoleRepository.Get(),
				Certifications = certificationRepository.Get(),
				User = u
			};
			EditViewModel editViewModel2 = editViewModel;
			editViewModel2.Provinces = await provinceWebService.GetProvince(base.Request);
			EditViewModel editViewModel3 = editViewModel;
			editViewModel3.Cities = await cityWebService.GetCity(base.Request, int.Parse(u.Province ?? "-1"));
			EditViewModel data = editViewModel;
			base.Session["TEMP_PHOTO"] = data.User.ProfilePhoto;
			return View(data);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Reviewer")]
		public new ActionResult Profile(ProfilePostViewModel data)
		{
			int id = ((User)base.Session[Key.REVIEWER]).Id;
			User status = userRepository.Find(id);
			status.Username = data.User.Username;
			if (data.User.Password != null && data.User.Password != "")
			{
				status.Password = data.User.Password.ToMD5();
			}
			status.ProfilePhoto = ((data.User.ProfilePhoto == null || data.User.ProfilePhoto == "") ? status.ProfilePhoto : data.User.ProfilePhoto);
			status.HomeNumber = data.User.HomeNumber;
			status.Email = data.User.Email;
			status.EmailIAI = data.User.EmailIAI;
			status.Phonenumber = data.User.Phonenumber;
			status.BirthPlace = data.User.BirthPlace;
			status.BirthDate = data.User.BirthDate;
			status.BankAccountNumber = data.User.BankAccountNumber;
			status.BankName = data.User.BankName;
			status.IdentityCardNumber = data.User.IdentityCardNumber;
			status.TaxNumber = data.User.TaxNumber;
			status.Gender = data.User.Gender;
			status.Address = data.User.Address;
			status.Province = data.User.Province;
			status.City = data.User.City;
			status.District = data.User.District;
			status.Job = data.User.Job;
			userRepository.DeleteEducations(status.UserEducations.ToList());
			userRepository.DeleteCertifications(status.UserCertifications.ToList());
			userRepository.DeleteJobHistories(status.UserJobHistories.ToList());
			foreach (UserEducation item3 in data.User.UserEducations.ToList())
			{
				UserEducation newDetail3 = new UserEducation();
				newDetail3.Name = item3.Name;
				newDetail3.Institute = item3.Institute;
				newDetail3.Period = item3.Period;
				status.UserEducations.Add(newDetail3);
			}
			foreach (UserCertification item2 in data.User.UserCertifications.ToList())
			{
				UserCertification newDetail2 = new UserCertification();
				newDetail2.Certification = item2.Certification;
				newDetail2.Date = item2.Date;
				newDetail2.SupportFilePath = item2.SupportFilePath;
				status.UserCertifications.Add(newDetail2);
			}
			foreach (UserJobHistory item in data.User.UserJobHistories.ToList())
			{
				UserJobHistory newDetail = new UserJobHistory();
				newDetail.Company = item.Company;
				newDetail.Period = item.Period;
				newDetail.Role = item.Role;
				status.UserJobHistories.Add(newDetail);
			}
			userRepository.Update(status);
			SendEmail(status.EmailIAI);
			SendEmail(status.Email);
			base.Session["TEMP_PHOTO"] = null;
			base.Session["Member Photo"] = "/Files/" + status.ProfilePhoto;
			return ResponseJson("successAndRedirect", "Profil telah berhasil diubah", base.Url.Action("Reviewer", "Home"));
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
					User u = userRepository.Find(item.Key);
					userRepository.DeleteCertifications(u.UserCertifications.ToList());
					userRepository.DeleteEducations(u.UserEducations.ToList());
					userRepository.DeleteJobHistories(u.UserJobHistories.ToList());
					userRepository.DeleteTypeDetails(u.UserTypeDetails.ToList());
					userRepository.Delete(u);
				}
			}
			return ResponseJson("successAndRedirect", "Reviewer berhasil dihapus", base.Url.Action("Index"));
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult GetReviewerByCaseRole(int roleId, int typeId, int certificationId)
		{
			List<User> reviewers = (from x in userRepository.GetReviewer()
									where x.UserTypeDetails.Where((UserTypeDetail y) => (roleId == 0 || y.CaseRoleId == roleId) && (typeId == 0 || y.CaseTypeId == typeId) && (certificationId == 0 || y.CertificationId == certificationId)).Count() > 0
									select new User
									{
										Id = x.Id,
										Username = x.Username
									}).ToList();
			return ResponseJson("success", JsonSerialize(reviewers));
		}
	}
}