using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Extensions;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.Reviewer;
using IAICertification.WebServices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;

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
            if (ModelState.IsValid)
            {
                if (data.Ids.Where(t => t.Value).Count() > 0)
                {
                    Session[Key.TUTOR_IDS] = data.Ids.Where(t => t.Value)
                                        .ToDictionary(t => t.Key, t => t.Value);
                    return ResponseJson("redirect", Url.Action("Edit"));
                }
            };

            return ResponseJson("redirect", Url.Action("Index"));
        }

        [AuthorizeUser(Type = "Admin")]
        public async Task<ActionResult> Create()
        {
            CreateViewModel data = new CreateViewModel()
            {
                CaseTypes = caseTypeRepository.Get(),
                CaseRoles = caseRoleRepository.Get(),
                Certifications = certificationRepository.Get(),
                Provinces = await provinceWebService.GetProvince(Request)
            };

            Session["TEMP_PHOTO"] = null;

            return View(data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Create(CreatePostViewModel data)
        {
            data.User.UserRole = userRoleRepository.Get().Where(x => x.Name.ToLower() == "reviewer").FirstOrDefault();
            //data.User.ProfilePhoto = Session["TEMP_PHOTO"] == null ? "" : Session["TEMP_PHOTO"].ToString();
            data.User.ProfilePhoto = data.User.ProfilePhoto == null || data.User.ProfilePhoto == "" ? "" : data.User.ProfilePhoto;

            foreach (var item in data.User.UserTypeDetails)
            {
                item.UserTypeId = userRoleRepository.FirstOrDefault(x => x.Name.ToLower() == "reviewer").UserTypes.FirstOrDefault().Id;
            }

            data.User.Password = data.User.Password.ToMD5();
            userRepository.Add(data.User);

            SendEmail(data.User.EmailIAI);
            SendEmail(data.User.Email);

            Session[Key.RESET_PASSWORD] = null;

            Session["TEMP_PHOTO"] = null;

            return ResponseJson("successAndRedirect", "Reviewer telah berhasil disimpan", Url.Action("Index", "Reviewer"));
        }

        [AuthorizeUser(Type = "Admin")]
        public async Task<ActionResult> Edit()
        {
            if (Session[Key.TUTOR_IDS] != null)
            {
                int id = ((Dictionary<int, bool>)Session[Key.TUTOR_IDS]).FirstOrDefault().Key;
                User u = userRepository.Find(id);

                EditViewModel data = new EditViewModel
                {
                    CaseTypes = caseTypeRepository.Get(),
                    CaseRoles = caseRoleRepository.Get(),
                    Certifications = certificationRepository.Get(),
                    User = u,
                    Provinces = await provinceWebService.GetProvince(Request),
                    Cities = await cityWebService.GetCity(Request, Int32.Parse(u.Province ?? "-1"))
                };

                Session["TEMP_PHOTO"] = data.User.ProfilePhoto;

                return View(data);
            }

            return RedirectToAction("Index");
        }

        [AuthorizeUser(Type = "Admin")]
        public void SendEmail(string to)
        {
            if (Session[Key.RESET_PASSWORD] != null)
            {
                // Send Email
                Email email = emailRepository.Find(4).Clone();

                email.Content = email.Content.Replace("{PASSWORD}", (string)Session[Key.RESET_PASSWORD]);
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
                return RedirectToAction("Edit");

            User status = userRepository.Find(data.User.Id);
            status.Username = data.User.Username;
            if (data.User.Password != null && data.User.Password != "")
            {
                status.Password = data.User.Password.ToMD5();
            }

            var a = Session["TEMP_PHOTO"];

            //status.ProfilePhoto = Session["TEMP_PHOTO"] == null ? status.ProfilePhoto : Session["TEMP_PHOTO"].ToString();
            status.ProfilePhoto = data.User.ProfilePhoto == null || data.User.ProfilePhoto == "" ? status.ProfilePhoto : data.User.ProfilePhoto;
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

            foreach (var item in data.User.UserTypeDetails)
            {
                UserTypeDetail newDetail = new UserTypeDetail();
                newDetail.UserId = status.Id;
                newDetail.UserTypeId = userRoleRepository.FirstOrDefault(x => x.Name.ToLower() == "reviewer").UserTypes.FirstOrDefault().Id;
                newDetail.CertificationId = item.CertificationId;
                newDetail.CaseRoleId = item.CaseRoleId;
                newDetail.CaseTypeId = item.CaseTypeId;
                newDetail.Cost = item.Cost;
                newDetail.MaxReview = item.MaxReview;
                status.UserTypeDetails.Add(newDetail);
            }

            //status.UserTypeDetails.ElementAt(0).Cost = data.User.UserTypeDetails.ElementAt(0).Cost;
            //status.UserTypeDetails.ElementAt(0).MaxReview = data.User.UserTypeDetails.ElementAt(0).MaxReview;

            foreach (var item in data.User.UserEducations.ToList())
            {
                UserEducation newDetail = new UserEducation();
                newDetail.Name = item.Name;
                newDetail.Institute = item.Institute;
                newDetail.Period = item.Period;
                status.UserEducations.Add(newDetail);
            }

            foreach (var item in data.User.UserCertifications.ToList())
            {
                UserCertification newDetail = new UserCertification();
                newDetail.Certification = item.Certification;
                newDetail.Date = item.Date;
                newDetail.SupportFilePath = item.SupportFilePath;
                status.UserCertifications.Add(newDetail);
            }

            foreach (var item in data.User.UserJobHistories.ToList())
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

            Session[Key.RESET_PASSWORD] = null;

            Session["TEMP_PHOTO"] = null;

            return ResponseJson("successAndRedirect", "Reviewer telah berhasil diubah", Url.Action("Index", "Reviewer"));
        }


        [AuthorizeUser(Type = "Reviewer")]
        public new async Task<ActionResult> Profile()
        {
            int id = ((User)Session[Key.USER]).Id;
            User u = userRepository.Find(id);

            EditViewModel data = new EditViewModel
            {
                CaseTypes = caseTypeRepository.Get(),
                CaseRoles = caseRoleRepository.Get(),
                Certifications = certificationRepository.Get(),
                User = u,
                Provinces = await provinceWebService.GetProvince(Request),
                Cities = await cityWebService.GetCity(Request, Int32.Parse(u.Province ?? "-1")),
            };

            Session["TEMP_PHOTO"] = data.User.ProfilePhoto;

            return View(data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Reviewer")]
        public new ActionResult Profile(ProfilePostViewModel data)
        {
            int id = ((User)Session[Key.USER]).Id;
            User status = userRepository.Find(id);
            status.Username = data.User.Username;
            if (data.User.Password != null && data.User.Password != "")
            {
                status.Password = data.User.Password.ToMD5();
            }

            //status.ProfilePhoto = Session["TEMP_PHOTO"] == null ? status.ProfilePhoto : Session["TEMP_PHOTO"].ToString();
            status.ProfilePhoto = data.User.ProfilePhoto == null || data.User.ProfilePhoto == "" ? status.ProfilePhoto : data.User.ProfilePhoto;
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

            foreach (var item in data.User.UserEducations.ToList())
            {
                UserEducation newDetail = new UserEducation();
                newDetail.Name = item.Name;
                newDetail.Institute = item.Institute;
                newDetail.Period = item.Period;
                status.UserEducations.Add(newDetail);
            }

            foreach (var item in data.User.UserCertifications.ToList())
            {
                UserCertification newDetail = new UserCertification();
                newDetail.Certification = item.Certification;
                newDetail.Date = item.Date;
                newDetail.SupportFilePath = item.SupportFilePath;
                status.UserCertifications.Add(newDetail);
            }

            foreach (var item in data.User.UserJobHistories.ToList())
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

            Session["TEMP_PHOTO"] = null;
            Session["Member Photo"] = "/Files/" + status.ProfilePhoto;

            return ResponseJson("successAndRedirect", "Profil telah berhasil diubah", Url.Action("Index", "Home"));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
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
                        User u = userRepository.Find(item.Key);
                        userRepository.DeleteCertifications(u.UserCertifications.ToList());
                        userRepository.DeleteEducations(u.UserEducations.ToList());
                        userRepository.DeleteJobHistories(u.UserJobHistories.ToList());
                        userRepository.DeleteTypeDetails(u.UserTypeDetails.ToList());

                        userRepository.Delete(u);
                    }
                }
            };

            return ResponseJson("successAndRedirect", "Reviewer berhasil dihapus", Url.Action("Index"));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult GetReviewerByCaseRole(int roleId, int typeId, int certificationId)
        {
            List<User> reviewers = (from x in userRepository.GetReviewer()
                                    .Where(x => x.UserTypeDetails.Where(y => (roleId == 0 ? true : y.CaseRoleId == roleId)
                                        && (typeId == 0 ? true : y.CaseTypeId == typeId)
                                        && (certificationId == 0 ? true : y.CertificationId == certificationId)
                                    ).Count() > 0)
                                    select new User
                                    {
                                        Id = x.Id,
                                        Username = x.Username
                                    }).ToList();

            return ResponseJson("success", JsonSerialize(reviewers));
        }
    }
}