using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Extensions;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.WebServices;
using IAICertification.ViewModels.Tutor;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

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

        [AuthorizeUser(Type = "Tutor|Reviewer")]
        public User CurrUser()
        {
            return (User)Session[Key.USER];
        }


        [AuthorizeUser(Type = "Tutor|Reviewer")]
        public void SendEmail(string to)
        {
            if (Session[Key.RESET_PASSWORD] != null)
            {
                // Send Email
                Email email = emailRepository.Find(4);

                email.Content = email.Content.Replace("{PASSWORD}", (string)Session[Key.RESET_PASSWORD]);
                email.Content = HttpUtility.HtmlDecode(email.Content);
                email.Send(to);

                Session[Key.RESET_PASSWORD] = null;
            }
        }

        public ActionResult Tutor()
        {
            if (Session[Key.MEMBER] == null)
            {
                return RedirectToAction("Login", "Auth");
            }

            User u = userRepository.Find(CurrUser().Id);

            EditViewModel data = new EditViewModel
            {
                UserTypes = userRoleRepository.GetTypes(x => x.UserRole.Name.ToLower() == "tutor").ToList(),
                User = u,
                Provinces = provinceWebService.GetProvince(Request),
                Cities = cityWebService.GetCity(Request, Int32.Parse(u.Province)),
                CaseRoles = caseRoleRepository.Get(),
                CaseTypes = caseTypeRepository.Get(),
                Certifications = certificationRepository.GetActive()
            };

            Session["TEMP_PHOTO"] = data.User.ProfilePhoto;

            return View(data);
        }

        public ActionResult Tutor(User data)
        {
            if (Session[Key.MEMBER] == null)
            {
                return RedirectToAction("Login", "Auth");
            }

            //if (ModelState.IsValid)
            //{
            //    return Content("error");
            //}

            if (data.Username == null || data.Username.Length == 0)
                return RedirectToAction("Edit");

            User status = userRepository.Find(CurrUser().Id);
            status.Username = data.Username;
            if (data.Password != null && data.Password != "")
            {
                status.Password = data.Password.ToMD5();
            }

            var a = Session["TEMP_PHOTO"];

            status.ProfilePhoto = Session["TEMP_PHOTO"] == null ? status.ProfilePhoto : Session["TEMP_PHOTO"].ToString();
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

            //userTypeDetailRepository.Delete(status.UserTypeDetails.ToList());
            userRepository.DeleteEducations(status.UserEducations.ToList());
            userRepository.DeleteCertifications(status.UserCertifications.ToList());
            userRepository.DeleteJobHistories(status.UserJobHistories.ToList());

            //foreach (var item in data.UserTypeDetails)
            //{
            //    UserTypeDetail newDetail = new UserTypeDetail();
            //    newDetail.UserId = status.Id;
            //    newDetail.UserTypeId = item.UserTypeId;
            //    newDetail.Cost = item.Cost;
            //    status.UserTypeDetails.Add(newDetail);
            //}

            foreach (var item in data.UserEducations)
            {
                UserEducation newDetail = new UserEducation();
                newDetail.UserId = status.Id;
                newDetail.Name = item.Name;
                newDetail.Institute = item.Institute;
                newDetail.Period = item.Period;
                status.UserEducations.Add(newDetail);
            }

            foreach (var item in data.UserCertifications)
            {
                UserCertification newDetail = new UserCertification();
                newDetail.UserId = status.Id;
                newDetail.Certification = item.Certification;
                newDetail.Date = item.Date;
                newDetail.SupportFilePath = item.SupportFilePath;
                status.UserCertifications.Add(newDetail);
            }

            foreach (var item in data.UserJobHistories)
            {
                UserJobHistory newDetail = new UserJobHistory();
                newDetail.UserId = status.Id;
                newDetail.Company = item.Company;
                newDetail.Period = item.Period;
                newDetail.Role = item.Role;
                status.UserJobHistories.Add(newDetail);
            }

            userRepository.Update(status);

            Session["TEMP_PHOTO"] = null;
            Session["Member Photo"] = "/Files/" + status.ProfilePhoto;

            SendEmail(status.EmailIAI);
            SendEmail(status.Email);

            return ResponseJson("successAndRedirect", "Profil telah berhasil diubah", Url.Action("Index", "Home"));
        }

        public ActionResult Reviewer()
        {
            if (Session[Key.MEMBER] == null)
            {
                return RedirectToAction("Login", "Auth");
            }

            User u = userRepository.Find(CurrUser().Id);

            EditViewModel data = new EditViewModel
            {
                CaseTypes = caseTypeRepository.Get(),
                CaseRoles = caseRoleRepository.Get(),
                Certifications = certificationRepository.Get(),
                User = u,
                Provinces = provinceWebService.GetProvince(Request),
                Cities = cityWebService.GetCity(Request, Int32.Parse(u.Province)),
            };

            Session["TEMP_PHOTO"] = data.User.ProfilePhoto;

            return View(data);
        }

        public ActionResult Reviewer()
        {
            return View();
        }
    }
}