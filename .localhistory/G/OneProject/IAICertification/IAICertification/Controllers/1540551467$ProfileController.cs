using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Extensions;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.WebServices;
using IAICertification.ViewModels;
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

            ViewModels.Tutor.EditViewModel data = new ViewModels.Tutor.EditViewModel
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
            if (Session[Key.USER] == null)
            {
                return RedirectToAction("Login", "Auth");
            }

            User u = userRepository.Find(CurrUser().Id);

            ViewModels.Reviewer.EditViewModel data = new ViewModels.Reviewer.EditViewModel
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

        public ActionResult Reviewer(ViewModels.Reviewer.EditPostViewModel data)
        {
            if (Session[Key.MEMBER] == null)
            {
                return RedirectToAction("Login", "Auth");
            }

            //if (ModelState.IsValid)
            //{
            //    return Content("error");
            //}

            if (data.User.Username == null || data.User.Username.Length == 0)
                return RedirectToAction("Edit");

            User status = userRepository.Find(CurrUser().Id);
            status.Username = data.User.Username;
            if (data.User.Password != null && data.User.Password != "")
            {
                status.Password = data.User.Password.ToMD5();
            }

            var a = Session["TEMP_PHOTO"];

            status.ProfilePhoto = Session["TEMP_PHOTO"] == null ? status.ProfilePhoto : Session["TEMP_PHOTO"].ToString();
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

            userRepository.DeleteEducations(status.UserEducations.ToList())
            userRepository.DeleteCertifications(status.UserCertifications.ToList())
            userRepository.DeleteJobHistories(status.UserJobHistories.ToList());
            foreach (var item in status.UserEducations.ToList())
            {
                userEducationRepository.Delete(item);
            }

            foreach (var item in status.UserCertifications.ToList())
            {
                userCertificationRepository.Delete(item);
            }

            foreach (var item in status.UserJobHistories.ToList())
            {
                userJobHistoryRepository.Delete(item);
            }

            //userTypeDetailRepository.Delete(status.UserTypeDetails.ToList());
            //userEducationRepository.Delete(status.UserEducations.ToList());
            //userCertificationRepository.Delete(status.UserCertifications.ToList());
            //userJobHistoryRepository.Delete(status.UserJobHistories.ToList());


            //foreach (var item in status.Certifications.ToList())
            //{
            //    if ((data.Certifications == null ? (new List<int>()) : data.Certifications.ToList()).Where(x => x == item.Id).Count() <= 0)
            //    {
            //        status.Certifications.Remove(item);
            //    }
            //}
            //foreach (var item in data.Certifications == null ? (new List<int>()) : data.Certifications.ToList())
            //{
            //    if (status.Certifications.Where(x => x.Id == item).Count() <= 0)
            //    {
            //        status.Certifications.Add(certificationRepository.Find(item));
            //    }
            //}

            //foreach (var item in status.CaseRoles.ToList())
            //{
            //    if ((data.CaseRoles == null ? (new List<int>()) : data.CaseRoles.ToList()).Where(x => x == item.Id).Count() <= 0)
            //    {
            //        status.CaseRoles.Remove(item);
            //    }
            //}
            //foreach (var item in data.CaseRoles == null ? (new List<int>()) : data.CaseRoles.ToList())
            //{
            //    if (status.CaseRoles.Where(x => x.Id == item).Count() <= 0)
            //    {
            //        status.CaseRoles.Add(caseRoleRepository.Find(item));
            //    }
            //}

            //foreach (var item in status.CaseTypes.ToList())
            //{
            //    if ((data.CaseTypes == null ? (new List<int>()) : data.CaseTypes.ToList()).Where(x => x == item.Id).Count() <= 0)
            //    {
            //        status.CaseTypes.Remove(item);
            //    }
            //}
            //foreach (var item in data.CaseTypes == null ? (new List<int>()) : data.CaseTypes.ToList())
            //{
            //    if (status.CaseTypes.Where(x => x.Id == item).Count() <= 0)
            //    {
            //        status.CaseTypes.Add(caseTypeRepository.Find(item));
            //    }
            //}

            //status.UserTypeDetails.ElementAt(0).Cost = data.User.UserTypeDetails.ElementAt(0).Cost;
            //status.UserTypeDetails.ElementAt(0).MaxReview = data.User.UserTypeDetails.ElementAt(0).MaxReview;

            //UserTypeDetail temp = new UserTypeDetail();
            //temp.UserId = status.Id;
            //temp.UserTypeId = data.User.UserTypeDetails.ElementAt(0).UserTypeId;
            //temp.Cost = data.User.UserTypeDetails.ElementAt(0).Cost;
            //status.UserTypeDetails.Add(temp);

            foreach (var item in data.User.UserEducations.ToList())
            {
                UserEducation newDetail = new UserEducation();
                //newDetail.UserId = status.Id;
                newDetail.Name = item.Name;
                newDetail.Institute = item.Institute;
                newDetail.Period = item.Period;
                status.UserEducations.Add(newDetail);
            }

            foreach (var item in data.User.UserCertifications.ToList())
            {
                UserCertification newDetail = new UserCertification();
                //newDetail.UserId = status.Id;
                newDetail.Certification = item.Certification;
                newDetail.Date = item.Date;
                newDetail.SupportFilePath = item.SupportFilePath;
                status.UserCertifications.Add(newDetail);
            }

            foreach (var item in data.User.UserJobHistories.ToList())
            {
                UserJobHistory newDetail = new UserJobHistory();
                //newDetail.UserId = status.Id;
                newDetail.Company = item.Company;
                newDetail.Period = item.Period;
                newDetail.Role = item.Role;
                status.UserJobHistories.Add(newDetail);
            }

            userRepository.Update(status);
            //userRepository.SaveChanges();

            SendEmail(status.EmailIAI);
            SendEmail(status.Email);

            Session["TEMP_PHOTO"] = null;
            Session["Member Photo"] = "/Files/" + status.ProfilePhoto;

            return ResponseJson("successAndRedirect", "Profil telah berhasil diubah", Url.Action("Index", "Home"));
        }
    }
}