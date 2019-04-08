using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Extensions;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.CaseMaking;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using static IAICertification.Extensions.Enums;

namespace IAICertification.Controllers
{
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
            return (User)Session[Key.USER];
        }

        [AuthorizeUser(Type = "Admin")]
        public User CurrAdmin()
        {
            return (User)Session[Key.ADMIN];
        }

        [AuthorizeUser (Type = "Tutor")]
        public ActionResult CaseMaking()
        {
            int user_id = CurrUser().Id;

            CaseMakingViewModel data = new CaseMakingViewModel
            {
                CaseMakerDetails = caseMakingRepository.GetCaseMakerDetail(x => x.UserId == user_id).OrderByDescending(x => x.Id).ToList()
            };

            return View(data);
        }

        [AuthorizeUser(Type = "Tutor")]
        public ActionResult CaseMakingDetail(int id)
        {
            CaseMakerDetail temp = caseMakingRepository.GetCaseMakerDetail(x => x.Id == id).FirstOrDefault();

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

            var reviews = caseMakingRepository
                .GetCaseReviewerDetail(x => x.UserId == user_id)
                .OrderByDescending(x => x.Id).ToList();
            var data = new CaseReviewViewModel
            {
                reviewerDetails = reviews
            };
            return View(data);
        }

        [AuthorizeUser(Type = "Reviewer")]
        public ActionResult CaseReviewDetail(int id)
        {
            var review = caseMakingRepository
                .GetCaseReviewerDetail(x => x.Id == id)
                .FirstOrDefault();
            var data = new CaseReviewDetailViewModel
            {
                reviewerDetail = review,
                Skip = caseMakingRepository.GetCaseReviewerDetail(x => x.Id < id && x.CaseMakingId == review.CaseMakingId).Sum(x => x.Count)
            };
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
                Statuses = new Dictionary<int, String>()
                            {
                                { (int)TrackingStatus.Selesai, TrackingStatus.Selesai.ToString() },
                                { (int)TrackingStatus.Belum_Selesai, TrackingStatus.Belum_Selesai.ToString().Replace("_", "") }
                }
            };

            if (Session[Key.CASE_MAKER_DETAIL] != null)
            {
                data.CaseMakerDetails = (List<CaseMakerDetail>)Session[Key.CASE_MAKER_DETAIL];
                Session[Key.CASE_MAKER_DETAIL] = null;

                if (Session[Key.CASE_MAKER_DETAIL_SEARCH] != null)
                {
                    TrackingPostViewModel temp = (TrackingPostViewModel)Session[Key.CASE_MAKER_DETAIL_SEARCH];
                    TempData["Certification"] = temp.CertificationId;
                    TempData["Course"] = temp.CourseId;
                    TempData["CaseRole"] = temp.CaseRoleId;
                    TempData["CaseType"] = temp.CaseTypeId;
                    TempData["Status"] = temp.StatusId;
                    TempData["StartDate"] = temp.StartDate.HasValue ? temp.StartDate.Value.ToShortDateString() : "";
                    TempData["EndDate"] = temp.EndDate.HasValue ? temp.EndDate.Value.ToShortDateString() : "";

                    Session[Key.CASE_MAKER_DETAIL_SEARCH] = null;
                }
            }

            return View(data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Tracking(TrackingPostViewModel temp)
        {
            Session[Key.CASE_MAKER_DETAIL] = caseMakingRepository.GetCaseMakerDetail(x =>
                (temp.CertificationId == 0 ? true : x.CaseMaking.Course.CertificationId == temp.CertificationId) &&
                (temp.CourseId == 0 ? true : x.CaseMaking.CourseId == temp.CourseId) &&
                (temp.CaseRoleId == 0 ? true : x.CaseMaking.CaseRoleId == temp.CaseRoleId) &&
                (temp.CaseTypeId == 0 ? true : x.CaseMaking.CaseTypeId == temp.CaseTypeId) &&
                (temp.StatusId == 0 ? true : (temp.StatusId == 1 ? x.Cases.Count() >= x.Count : x.Cases.Count() < x.Count)) &&
                (temp.StartDate == null ? true : x.StartDate >= temp.StartDate) &&
                (temp.EndDate == null ? true : x.EndDate <= temp.EndDate))
                .Distinct()
                .ToList();

            Session[Key.CASE_MAKER_DETAIL_SEARCH] = temp;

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
                Statuses = new Dictionary<int, String>()
                            {
                                { (int)TrackingStatus.Selesai, TrackingStatus.Selesai.ToString() },
                                { (int)TrackingStatus.Belum_Selesai, TrackingStatus.Belum_Selesai.ToString().Replace("_", "") }
                }
            };

            if (Session[Key.CASE_REVIEWER_DETAIL] != null)
            {
                data.CaseReviewerDetails = (List<CaseReviewerDetail>)Session[Key.CASE_REVIEWER_DETAIL];
                Session[Key.CASE_REVIEWER_DETAIL] = null;

                if (Session[Key.CASE_REVIEWER_DETAIL_SEARCH] != null)
                {
                    TrackingPostViewModel temp = (TrackingPostViewModel)Session[Key.CASE_REVIEWER_DETAIL_SEARCH];
                    TempData["Certification"] = temp.CertificationId;
                    TempData["Course"] = temp.CourseId;
                    TempData["CaseRole"] = temp.CaseRoleId;
                    TempData["CaseType"] = temp.CaseTypeId;
                    TempData["Status"] = temp.StatusId;
                    TempData["StartDate"] = temp.StartDate.HasValue ? temp.StartDate.Value.ToShortDateString() : "";
                    TempData["EndDate"] = temp.EndDate.HasValue ? temp.EndDate.Value.ToShortDateString() : "";

                    Session[Key.CASE_REVIEWER_DETAIL_SEARCH] = null;
                }
            }

            return View(data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult ReviewTracking(TrackingPostViewModel temp)
        {
            Session[Key.CASE_REVIEWER_DETAIL] = caseMakingRepository.GetCaseReviewerDetail(x =>
                (temp.CertificationId == 0 ? true : x.CaseMaking.Course.CertificationId == temp.CertificationId) &&
                (temp.CourseId == 0 ? true : x.CaseMaking.CourseId == temp.CourseId) &&
                (temp.CaseRoleId == 0 ? true : x.CaseMaking.CaseRoleId == temp.CaseRoleId) &&
                (temp.CaseTypeId == 0 ? true : x.CaseMaking.CaseTypeId == temp.CaseTypeId) &&
                (temp.StatusId == 0 ? true : (temp.StatusId == 1 ? x.CaseReviews.Select(z => z.CaseId).Distinct().Count() >= x.Count : x.CaseReviews.Select(z => z.CaseId).Distinct().Count() < x.Count)) &&
                (temp.StartDate == null ? true : x.StartDate >= temp.StartDate) &&
                (temp.EndDate == null ? true : x.EndDate <= temp.EndDate))
                .Distinct()
                .ToList();

            Session[Key.CASE_REVIEWER_DETAIL_SEARCH] = temp;

            return RedirectToAction("ReviewTracking");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Email(int id, string type)
        {
            Email email = emailRepository.Find(type == "casemaking" ? 2 : 3).Clone();

            string[] data = new string[10];

            if (type == "casemaking")
            {
                CaseMakerDetail detail = caseMakingRepository.GetCaseMakerDetail(id);
                data[0] = detail.CaseMaking.Course.Certification.Name;
                data[1] = detail.CaseMaking.Course.Name;
                data[2] = detail.CaseMaking.CaseType.Name;
                data[3] = detail.CaseMaking.CaseRole.Name;
                data[4] = detail.StartDate.ToShortDateString();
                data[5] = detail.EndDate.ToShortDateString();
                data[6] = detail.User.EmailIAI;
                data[7] = detail.User.Email;
            }
            else
            {
                CaseReviewerDetail detail = caseMakingRepository.GetCaseReviewerDetail(id);
                data[0] = detail.CaseMaking.Course.Certification.Name;
                data[1] = detail.CaseMaking.Course.Name;
                data[2] = detail.CaseMaking.CaseType.Name;
                data[3] = detail.CaseMaking.CaseRole.Name;
                data[4] = detail.StartDate.ToShortDateString();
                data[5] = detail.EndDate.ToShortDateString();
                data[6] = detail.User.EmailIAI;
                data[7] = detail.User.Email;
            }

            email.Content = email.Content
                                .Replace("{SERTIFIKASI}", data[0])
                                .Replace("{SUBJEKUJIAN}", data[1])
                                .Replace("{JENISSOAL}", data[2])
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
                CaseMakings = caseMakingRepository.Get()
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
                    Session[Key.CASE_MAKING_IDS] = data.Ids.Where(t => t.Value)
                                        .ToDictionary(t => t.Key, t => t.Value);
                    return ResponseJson("redirect", Url.Action("Edit"));
                }
            };

            return ResponseJson("redirect", Url.Action("Index"));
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

            foreach (var item in data.CaseReviewerDetails.ToList())
            {
                List<UserTypeDetail> detailTemp = userRepository.Find(item.UserId).UserTypeDetails.Where(x => x.UserType.Name.ToLower() == "reviewer"
                    && x.CertificationId == cTemp.CertificationId
                    && x.CaseTypeId == data.CaseTypeId
                    && x.CaseRoleId == data.CaseRoleId).ToList();

                if (detailTemp.Count() <= 0 || item.Count > detailTemp.FirstOrDefault().MaxReview)
                {
                    return ResponseJson("error", "Terdapat reviewer yang melebihi batas maximum reviewnya");
                }
            }

            caseMakingRepository.Add(data);

            Email e = emailRepository.Find(1003).Clone().Clone();
            string content_ori = e.Content;
            string content = e.Content;

            foreach (var item in data.CaseMakerDetails.ToList())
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
                content = content.Replace("{TANGGALMULAI}", item.StartDate.ToShortDateString());
                content = content.Replace("{TANGGALAKHIR}", item.EndDate.ToShortDateString());
                content = content.Replace("{NOTES}", item.Notes);

                Notification n = new Notification
                {
                    From = CurrAdmin().Id.ToString(),
                    To = item.UserId.ToString(),
                    Subject = "Jadwal Pembuatan Soal",
                    SendOn = DateTime.Now,
                    Content = content,
                };
                notificationRepository.Add(n);

                item.User = userRepository.Find(item.UserId);

                e.Content = content;

                SendEmail(item.User.Email, e);
                SendEmail(item.User.EmailIAI, e);
            }

            e = emailRepository.Find(1004).Clone();
            content_ori = e.Content;
            content = e.Content;

            foreach (var item in data.CaseReviewerDetails.ToList())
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
                content = content.Replace("{TANGGALMULAI}", item.StartDate.ToShortDateString());
                content = content.Replace("{TANGGALAKHIR}", item.EndDate.ToShortDateString());
                content = content.Replace("{NOTES}", item.Notes);

                Notification n = new Notification
                {
                    From = CurrAdmin().Id.ToString(),
                    To = item.UserId.ToString(),
                    Subject = "Jadwal Review Soal",
                    SendOn = DateTime.Now,
                    Content = content,
                };
                notificationRepository.Add(n);

                item.User = userRepository.Find(item.UserId);

                e.Content = content;

                SendEmail(item.User.Email, e);
                SendEmail(item.User.EmailIAI, e);
            }

            return ResponseJson("successAndRedirect", "Pengaturan pembuat soal dan reviewer telah disimpan", Url.Action("Index"));
        }

        [AuthorizeUser(Type = "Admin")]
        public void SendEmail(string to, Email e)
        {
            if (to != null && to != "") e.Send(to);
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult Edit()
        {
            if (Session[Key.CASE_MAKING_IDS] != null)
            {
                Dictionary<int, bool> ids = (Dictionary<int, bool>)Session[Key.CASE_MAKING_IDS];

                EditViewModel data = new EditViewModel()
                {
                    CaseMakings = caseMakingRepository.Get(ids.Select(x => x.Key).ToList()),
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
            foreach (var item in data.CaseReviewerDetails.ToList())
            {
                if (item.Count > userRepository.Find(item.UserId).UserTypeDetails.Where(x => x.UserType.Name.ToLower() == "reviewer").FirstOrDefault().MaxReview)
                {
                    return ResponseJson("error", "Terdapat reviewer yang melebihi batas maximum reviewnya");
                }
            }

            CaseMaking temp = caseMakingRepository.Find(data.Id);

            temp.CaseRoleId = data.CaseRoleId;
            temp.CaseTypeId = data.CaseTypeId;
            temp.CourseId = data.CourseId;

            foreach (var item in temp.CaseMakerDetails.ToList())
            {
                if (data.CaseMakerDetails.Where(x => x.Id == item.Id).Count() <= 0)
                {
                    caseMakingRepository.RemoveCaseMakerDetail(item);
                }
                else
                {
                    CaseMakerDetail detail = data.CaseMakerDetails.Where(x => x.Id == item.Id).FirstOrDefault();

                    item.UserId = detail.UserId;
                    item.Count = detail.Count;
                    item.StartDate = detail.StartDate;
                    item.EndDate = detail.EndDate;
                    item.Notes = detail.Notes;
                }
            }

            foreach (var item in data.CaseMakerDetails.ToList())
            {
                if (temp.CaseMakerDetails.Where(x => x.Id == item.Id).Count() <= 0)
                    temp.CaseMakerDetails.Add(item);
            }

            foreach (var item in temp.CaseReviewerDetails.ToList())
            {
                if (data.CaseReviewerDetails.Where(x => x.Id == item.Id).Count() <= 0)
                {
                    caseMakingRepository.RemoveCaseReviewerDetail(item);
                }
                else
                {
                    CaseReviewerDetail detail = data.CaseReviewerDetails.Where(x => x.Id == item.Id).FirstOrDefault();

                    item.UserId = detail.UserId;
                    item.Count = detail.Count;
                    item.StartDate = detail.StartDate;
                    item.EndDate = detail.EndDate;
                    item.Notes = detail.Notes;
                }
            }

            foreach (var item in data.CaseReviewerDetails.ToList())
            {
                if (temp.CaseReviewerDetails.Where(x => x.Id == item.Id).Count() <= 0)
                    temp.CaseReviewerDetails.Add(item);
            }

            caseMakingRepository.Update(temp);
            return ResponseJson("successAndRedirect", "Pengaturan pembuat soal dan reviewer telah diubah", Url.Action("Index"));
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
                        CaseMaking cm = caseMakingRepository.Find(item.Key);

                        foreach (var cmd in cm.CaseMakerDetails.ToList())
                        {
                            caseMakingRepository.RemoveCaseMakerDetail(cmd);
                        }

                        foreach (var crd in cm.CaseReviewerDetails.ToList())
                        {
                            caseMakingRepository.RemoveCaseReviewerDetail(crd);
                        }

                        caseMakingRepository.Delete(cm);
                    }
                }
            };

            return ResponseJson("successAndRedirect", "Pengaturan pembuat soal dan reviewer telah dihapus", Url.Action("Index"));
        }
    }
}