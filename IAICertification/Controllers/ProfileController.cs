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
using IAICertification.ViewModels.Tutor;
using IAICertification.WebServices;

namespace IAICertification.Controllers
{

	public class ProfileController : BaseController
	{
		private UserRepository userRepository;

		private EmailRepository emailRepository;

		private UserRoleRepository userRoleRepository;

		private CaseRoleRepository caseRoleRepository;

		private CaseTypeRepository caseTypeRepository;

		private CertificationRepository certificationRepository;

		private CityWebService cityWebService;

		private ProvinceWebService provinceWebService;

		public ProfileController()
		{
			userRepository = UserRepository.GetInstance();
			emailRepository = EmailRepository.GetInstance();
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

		[AuthorizeUser(Type = "Tutor")]
		public void SendEmailTutor(string to)
		{
			SendEmailTutorReviewer(to);
		}

		[AuthorizeUser(Type = "Reviewer")]
		public void SendEmailReviewer(string to)
		{
			SendEmailTutorReviewer(to);
		}

		[AuthorizeUser(Type = "Tutor|Reviewer")]
		public void SendEmailTutorReviewer(string to)
		{
			if (base.Session[Key.RESET_PASSWORD] != null)
			{
				Email email = emailRepository.Find(4).Clone();
				email.Content = email.Content.Replace("{PASSWORD}", (string)base.Session[Key.RESET_PASSWORD]);
				email.Content = HttpUtility.HtmlDecode(email.Content);
				email.Send(to);
				base.Session[Key.RESET_PASSWORD] = null;
			}
		}

		[AuthorizeUser(Type = "Tutor")]
		public async Task<ActionResult> Tutor()
		{
			User u = userRepository.Find(CurrTutor().Id);
			IAICertification.ViewModels.Tutor.EditViewModel editViewModel = new IAICertification.ViewModels.Tutor.EditViewModel
			{
				UserTypes = userRoleRepository.GetTypes((UserType x) => x.UserRole.Name.ToLower() == "tutor").ToList(),
				User = u
			};
			IAICertification.ViewModels.Tutor.EditViewModel editViewModel2 = editViewModel;
			editViewModel2.Provinces = await provinceWebService.GetProvince(base.Request);
			IAICertification.ViewModels.Tutor.EditViewModel editViewModel3 = editViewModel;
			editViewModel3.Cities = await cityWebService.GetCity(base.Request, int.Parse(u.Province ?? "-1"));
			editViewModel.CaseRoles = caseRoleRepository.Get();
			editViewModel.CaseTypes = caseTypeRepository.Get();
			editViewModel.Certifications = certificationRepository.GetActive();
			IAICertification.ViewModels.Tutor.EditViewModel data = editViewModel;
			base.Session["TEMP_PHOTO"] = data.User.ProfilePhoto;
			return View(data);
		}

		[AuthorizeUser(Type = "Tutor")]
		public ActionResult Tutor(User data)
		{
			if (data.Username == null || data.Username.Length == 0)
			{
				return RedirectToAction("Tutor");
			}
			User status = userRepository.Find(CurrTutor().Id);
			status.Username = data.Username;
			if (data.Password != null && data.Password != "")
			{
				status.Password = data.Password.ToMD5();
			}
			object a = base.Session["TEMP_PHOTO"];
			status.ProfilePhoto = ((base.Session["TEMP_PHOTO"] == null) ? status.ProfilePhoto : base.Session["TEMP_PHOTO"].ToString());
			status.HomeNumber = data.HomeNumber;
			status.Email = data.Email;
			status.EmailIAI = data.EmailIAI;
			status.Phonenumber = data.Phonenumber;
			status.BirthPlace = data.BirthPlace;
			status.BirthDate = data.BirthDate;
			status.BankAccountNumber = data.BankAccountNumber;
			status.BankName = data.BankName;
			status.IdentityCardNumber = data.IdentityCardNumber;
			status.TaxNumber = data.TaxNumber;
			status.Gender = data.Gender;
			status.Address = data.Address;
			status.Province = data.Province;
			status.City = data.City;
			status.District = data.District;
			status.Job = data.Job;
			userRepository.DeleteEducations(status.UserEducations.ToList());
			userRepository.DeleteCertifications(status.UserCertifications.ToList());
			userRepository.DeleteJobHistories(status.UserJobHistories.ToList());
			foreach (UserEducation item3 in data.UserEducations)
			{
				UserEducation newDetail3 = new UserEducation();
				newDetail3.UserId = status.Id;
				newDetail3.Name = item3.Name;
				newDetail3.Institute = item3.Institute;
				newDetail3.Period = item3.Period;
				status.UserEducations.Add(newDetail3);
			}
			foreach (UserCertification item2 in data.UserCertifications)
			{
				UserCertification newDetail2 = new UserCertification();
				newDetail2.UserId = status.Id;
				newDetail2.Certification = item2.Certification;
				newDetail2.Date = item2.Date;
				newDetail2.SupportFilePath = item2.SupportFilePath;
				status.UserCertifications.Add(newDetail2);
			}
			foreach (UserJobHistory item in data.UserJobHistories)
			{
				UserJobHistory newDetail = new UserJobHistory();
				newDetail.UserId = status.Id;
				newDetail.Company = item.Company;
				newDetail.Period = item.Period;
				newDetail.Role = item.Role;
				status.UserJobHistories.Add(newDetail);
			}
			userRepository.Update(status);
			base.Session["TEMP_PHOTO"] = null;
			base.Session["Member Photo"] = "/Files/" + status.ProfilePhoto;
			SendEmailTutor(status.EmailIAI);
			SendEmailTutor(status.Email);
			return ResponseJson("successAndRedirect", "Profil telah berhasil diubah", base.Url.Action("Tutor", "Home"));
		}

		[AuthorizeUser(Type = "Reviewer")]
		public async Task<ActionResult> Reviewer()
		{
			User u = userRepository.Find(CurrReviewer().Id);
			IAICertification.ViewModels.Reviewer.EditViewModel editViewModel = new IAICertification.ViewModels.Reviewer.EditViewModel
			{
				CaseTypes = caseTypeRepository.Get(),
				CaseRoles = caseRoleRepository.Get(),
				Certifications = certificationRepository.Get(),
				User = u
			};
			IAICertification.ViewModels.Reviewer.EditViewModel editViewModel2 = editViewModel;
			editViewModel2.Provinces = await provinceWebService.GetProvince(base.Request);
			IAICertification.ViewModels.Reviewer.EditViewModel editViewModel3 = editViewModel;
			editViewModel3.Cities = await cityWebService.GetCity(base.Request, int.Parse(u.Province ?? "-1"));
			IAICertification.ViewModels.Reviewer.EditViewModel data = editViewModel;
			base.Session["TEMP_PHOTO"] = data.User.ProfilePhoto;
			return View(data);
		}

		[AuthorizeUser(Type = "Reviewer")]
		public ActionResult Reviewer(EditPostViewModel data)
		{
			if (data.User.Username == null || data.User.Username.Length == 0)
			{
				return RedirectToAction("Reviewer");
			}
			User status = userRepository.Find(CurrReviewer().Id);
			status.Username = data.User.Username;
			if (data.User.Password != null && data.User.Password != "")
			{
				status.Password = data.User.Password.ToMD5();
			}
			object a = base.Session["TEMP_PHOTO"];
			status.ProfilePhoto = ((base.Session["TEMP_PHOTO"] == null) ? status.ProfilePhoto : base.Session["TEMP_PHOTO"].ToString());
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
			SendEmailReviewer(status.EmailIAI);
			SendEmailReviewer(status.Email);
			base.Session["TEMP_PHOTO"] = null;
			base.Session["Member Photo"] = "/Files/" + status.ProfilePhoto;
			return ResponseJson("successAndRedirect", "Profil telah berhasil diubah", base.Url.Action("Reviewer", "Home"));
		}
	}
}