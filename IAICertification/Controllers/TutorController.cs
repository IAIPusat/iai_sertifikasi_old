using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Extensions;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.Tutor;
using IAICertification.WebServices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;

namespace IAICertification.Controllers
{
    public class TutorController : UserController
    {
        private UserRepository userRepository;
        private CaseRoleRepository caseRoleRepository;
        private EmailRepository emailRepository;
        private ProvinceWebService provinceWebService;
        private CityWebService cityWebService;
        private CaseTypeRepository caseTypeRepository;
        private CertificationRepository certificationRepository;
        private UserRoleRepository userRoleRepository;

        public TutorController()
        {
            userRepository = UserRepository.GetInstance();
            caseRoleRepository = CaseRoleRepository.GetInstance();
            emailRepository = EmailRepository.GetInstance();
            provinceWebService = ProvinceWebService.GetInstance();
            cityWebService = CityWebService.GetInstance();
            caseTypeRepository = CaseTypeRepository.GetInstance();
            certificationRepository = CertificationRepository.GetInstance();
            userRoleRepository = UserRoleRepository.GetInstance();
        }

        public ActionResult Tutor()
        {
            return RedirectToAction("Tutor", "Auth");
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult Index()
        {
            IndexViewModel data = new IndexViewModel
            {
                Users = userRepository.GetTutor()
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
                UserTypes = userRoleRepository.FirstOrDefault(x => x.Name.ToLower() == "tutor").UserTypes.ToList(),
                Provinces = await provinceWebService.GetProvince(Request),
                CaseRoles = caseRoleRepository.Get(),
                CaseTypes = caseTypeRepository.Get(),
                Certifications = certificationRepository.GetActive()
            };

            Session["TEMP_PHOTO"] = null;

            return View(data);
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

                Session[Key.RESET_PASSWORD] = null;
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Create(User User)
        {
            User.UserRole = userRoleRepository.Get().Where(x => x.Name.ToLower() == "tutor").FirstOrDefault();
            //User.ProfilePhoto = Session["TEMP_PHOTO"] == null ? "" : Session["TEMP_PHOTO"].ToString();
            User.ProfilePhoto = User.ProfilePhoto == null || User.ProfilePhoto == "" ? "" : User.ProfilePhoto;
            User.Password = User.Password.ToMD5();
            userRepository.Add(User);

            Session["TEMP_PHOTO"] = null;

            SendEmail(User.EmailIAI);
            SendEmail(User.Email);

            return ResponseJson("successAndRedirect", "Tutor telah berhasil disimpan", Url.Action("Index", "Tutor"));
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
                    UserTypes = userRoleRepository.FirstOrDefault(x => x.Name.ToLower() == "tutor").UserTypes.ToList(),
                    User = u,
                    Provinces = await provinceWebService.GetProvince(Request),
                    Cities = await cityWebService.GetCity(Request, Int32.Parse(u.Province ?? "-1")),
                    CaseRoles = caseRoleRepository.Get(),
                    CaseTypes = caseTypeRepository.Get(),
                    Certifications = certificationRepository.GetActive()
                };

                Session["TEMP_PHOTO"] = data.User.ProfilePhoto;

                return View(data);
            }

            return RedirectToAction("Index");
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Edit(User data)
        {
            if (data.Username == null || data.Username.Length == 0)
                return RedirectToAction("Edit");

            User status = userRepository.Find(data.Id);
            status.Username = data.Username;
            if (data.Password != null && data.Password != "")
            {
                status.Password = data.Password.ToMD5();
            }

            //status.ProfilePhoto = Session["TEMP_PHOTO"] == null ? status.ProfilePhoto : Session["TEMP_PHOTO"].ToString();
            status.ProfilePhoto = data.ProfilePhoto == null || data.ProfilePhoto == "" ? status.ProfilePhoto : data.ProfilePhoto;
            status.HomeNumber = data.HomeNumber;
            status.EmailIAI = data.EmailIAI;
            status.Email = data.Email;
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

            userRepository.DeleteTypeDetails(status.UserTypeDetails.ToList());
            userRepository.DeleteEducations(status.UserEducations.ToList());
            userRepository.DeleteCertifications(status.UserCertifications.ToList());
            userRepository.DeleteJobHistories(status.UserJobHistories.ToList());

            foreach (var item in data.UserTypeDetails)
            {
                UserTypeDetail newDetail = new UserTypeDetail();
                newDetail.UserId = status.Id;
                newDetail.UserTypeId = item.UserTypeId;
                newDetail.CertificationId = item.CertificationId;
                newDetail.CaseRoleId = item.CaseRoleId;
                newDetail.CaseTypeId = item.CaseTypeId;
                newDetail.Cost = item.Cost;
                status.UserTypeDetails.Add(newDetail);
            }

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

            SendEmail(status.EmailIAI);
            SendEmail(status.Email);

            return ResponseJson("successAndRedirect", "Tutor telah berhasil diubah", Url.Action("Index", "Tutor"));
        }

        [AuthorizeUser(Type = "Tutor")]
        public new async Task<ActionResult> Profile()
        {
            int id = ((User)Session[Key.USER]).Id;
            User u = userRepository.Find(id);

            EditViewModel data = new EditViewModel
            {
                UserTypes = userRoleRepository.GetTypes(x => x.UserRole.Name.ToLower() == "tutor").ToList(),
                User = u,
                Provinces = await provinceWebService.GetProvince(Request),
                Cities = await cityWebService.GetCity(Request, Int32.Parse(u.Province ?? "-1")),
                CaseRoles = caseRoleRepository.Get(),
                CaseTypes = caseTypeRepository.Get(),
                Certifications = certificationRepository.GetActive()
            };

            Session["TEMP_PHOTO"] = data.User.ProfilePhoto;

            return View(data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Tutor")]
        public new ActionResult Profile(User data)
        {
            int id = ((User)Session[Key.USER]).Id;
            User status = userRepository.Find(id);

            status.Username = data.Username;
            if (data.Password != null && data.Password != "")
            {
                status.Password = data.Password.ToMD5();
            }

            //status.ProfilePhoto = Session["TEMP_PHOTO"] == null ? status.ProfilePhoto : Session["TEMP_PHOTO"].ToString();
            status.ProfilePhoto = data.ProfilePhoto == null || data.ProfilePhoto == "" ? status.ProfilePhoto : data.ProfilePhoto;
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

            return ResponseJson("successAndRedirect", "Tutor berhasil dihapus", Url.Action("Index"));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult GetTutorByCaseRole(int roleId, int typeId, int certificationId)
        {
            List<User> users = (from x in userRepository.GetTutor()
                                    .Where(x => x.UserTypeDetails.Where(y => y.UserType.Name.ToLower() == "pembuat soal"
                                        && (roleId == 0 ? true : y.CaseRoleId == roleId)
                                        && (typeId == 0 ? true : y.CaseTypeId == typeId)
                                        && (certificationId == 0 ? true : y.CertificationId == certificationId)
                                    ).Count() > 0)
                                select new User
                                {
                                    Id = x.Id,
                                    Username = x.Username
                                }).ToList();

            return ResponseJson("success", JsonSerialize(users));
        }
    }
}