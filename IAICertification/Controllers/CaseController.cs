using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Extensions;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.Case;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Web;
using System.Web.Mvc;
using static IAICertification.Extensions.Enums;

namespace IAICertification.Controllers
{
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

        [AuthorizeUser(Type = "Tutor|Reviewer")]
        public User CurrUser()
        {
            return (User)Session[Key.USER];
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult Index()
        {
            List<CaseMaking> caseHeaders = null;

            //if (Request.Params["DisplayHistory"] == "display")
            //{
            DateTime now = DateTime.Now.Date;
            string display = Request.Params["DisplayHistory"] ?? "";

            caseHeaders = Session["Search Case"] == null ?
                            caseMakingRepository.Get().Where(x => x.CaseMakerDetails.Sum(y => y.Cases
                                        .Where(z => z.CaseReviews.Count() > 0 && z.CaseStatus() == Enums.CaseStatusDesc.Diterima.ToString() && (display == "display" ? true : (
                                                        (z.EfectiveStartDate <= now || !z.EfectiveStartDate.HasValue)
                                                        && (z.EfectiveEndDate >= now || !z.EfectiveEndDate.HasValue)
                                                        && (z.ExpiredDate >= now || !z.ExpiredDate.HasValue))))
                                        .Count()) > 0).ToList() : (List<CaseMaking>)Session["Search Case"];
            //}
            //else if (Request.Params["DisplayHistory"] == null || Request.Params["DisplayHistory"] == "" || Request.Params["DisplayHistory"] == "no")
            //{
            //    caseHeaders = Session["Search Case"] == null ? caseMakingRepository.Get() : (List<CaseMaking>)Session["Search Case"];
            //    caseHeaders = caseHeaders.Where(x => (x.CaseMakerDetails.SelectMany(y => y.Cases).FirstOrDefault().EfectiveEndDate == null ||
            //            x.CaseMakerDetails.SelectMany(y => y.Cases).FirstOrDefault().EfectiveEndDate >= DateTime.Now)
            //        ).ToList();
            //}

            IndexViewModel viewModel = new IndexViewModel()
            {
                //CaseHeaders = caseHeaders.Where(x => x.CaseMakerDetails.SelectMany(y => y.Cases).Where(y => y.CaseReviews.Count() > 0 &&
                //                                y.CaseStatus() == CaseStatusDesc.Diterima.ToString()).Count() > 0).ToList(),
                CaseHeaders = caseHeaders,
                DisplayHistory = Request.Params["DisplayHistory"],
                CaseDifficulties = caseDifficultyRepository.Get(),
                Certifications = certificationRepository.GetActive(),
                CaseRoles = caseRoleRepository.Get(),
                CaseTypes = caseTypeRepository.Get()
            };

            if (Session["SearchCaseViewModel"] != null)
            {
                SearchCaseViewModel data = (SearchCaseViewModel)Session["SearchCaseViewModel"];
                TempData["Certification"] = data.CertificationId;
                TempData["Course"] = data.CourseId;
                TempData["CaseType"] = data.CaseTypeId;
                TempData["CaseRole"] = data.CaseRoleId;
                if (viewModel.DisplayHistory != "no")
                    viewModel.DisplayHistory = data.DisplayHistory;
            }

            Session["Search Case"] = null;
            Session["SearchCaseViewModel"] = null;

            return View(viewModel);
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
                    Session[Key.CASE_EXPIRE_SETTING_IDS] = data.Ids.Where(t => t.Value)
                                        .ToDictionary(t => t.Key, t => t.Value);
                    return ResponseJson("redirect", Url.Action("Expire"));
                }
            };

            return ResponseJson("redirect", Url.Action("Index"));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult SearchCase(SearchCaseViewModel data)
        {
            DateTime now = DateTime.Now.Date;
            string display = data.DisplayHistory ?? "";

            Session["Search Case"] = caseMakingRepository.Get(x => (data.CertificationId == 0 ? true : x.Course.CertificationId == data.CertificationId)
                        && (data.CourseId == 0 ? true : x.CourseId == data.CourseId)
                        && (data.CaseTypeId == 0 ? true : x.CaseTypeId == data.CaseTypeId)
                        && (data.CaseRoleId == 0 ? true : x.CaseRoleId == data.CaseRoleId))
                        .Where(x => x.CaseMakerDetails.Sum(y => y.Cases.Where(z => z.CaseReviews.Count() > 0 && z.CaseStatus() == Enums.CaseStatusDesc.Diterima.ToString() && (display == "display" ? true : (
                                                            (z.EfectiveStartDate <= now || !z.EfectiveStartDate.HasValue)
                                                        && (z.EfectiveEndDate >= now || !z.EfectiveEndDate.HasValue)
                                                        && (z.ExpiredDate >= now || !z.ExpiredDate.HasValue)))).Count()) > 0).ToList();

            Session["SearchCaseViewModel"] = data;

            return RedirectToAction("Index");
        }

        [AuthorizeUser(Type = "Tutor")]
        public ActionResult Edit()
        {
            Session["TEMP_PHOTO"] = null;

            int userId = CurrUser().Id;

            DateTime curr = DateTime.Now.Date;

            List<CaseMakerDetail> caseMakerDetails = caseMakingRepository.GetCaseMakerDetail(x =>
                x.User.Id == userId &&
                x.StartDate <= curr &&
                x.EndDate >= curr)
                .Where(x => x.Cases.Where(y => y.CaseReviews.Count() <= 0).Count() > 0 ||
                        x.Cases.Where(y => y.CaseStatus() != CaseStatusDesc.Diterima.ToString() &&
                            y.CaseReviews.Count() > 0 && y.CaseReviews.LastOrDefault().ReviewDate.Date.AddDays(14) >= DateTime.Now.Date).Count() > 0)
                .Distinct()
                .ToList();

            EditViewModel data = new EditViewModel
            {
                CaseMakerDetails = caseMakerDetails,
                CaseDifficulties = caseDifficultyRepository.Get(),
                CaseId = (int)(Session[Key.REVISION_CASE_ID] ?? 0),
            };

            Session[Key.REVISION_CASE_ID] = null;

            return View(data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Tutor")]
        public ActionResult Edit(EditPostViewModel temp)
        {
            Case old = caseRepository.Find(temp.Case.Id);

            Case backup = (from x in caseRepository.Get(x => x.Id == temp.Case.Id)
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
            backup.CaseChoices = (from x in old.CaseChoices
                                  select new CaseChoice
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
                foreach (var item in temp.Case.CaseChoices.ToList())
                {
                    if (item.Id == temp.Case.CaseChoiceId)
                    {
                        choice = idx;
                    }

                    if (old.CaseChoices.Where(x => x.Id == item.Id).Count() > 0)
                    {
                        old.CaseChoices.Where(x => x.Id == item.Id).First().Answer = item.Answer;
                        old.CaseChoices.Where(x => x.Id == item.Id).First().AnswerImage = item.AnswerImage;
                    }
                    else
                    {
                        item.Id = 0;
                        old.CaseChoices.Add(item);
                    }

                    idx++;
                }

                foreach (var item in old.CaseChoices.ToList())
                {
                    if (temp.Case.CaseChoices.Where(x => x.Id == item.Id).Count() <= 0)
                    {
                        caseRepository.RemoveChoice(item);
                    }
                }
            }
            else
            {
                old.Answer = temp.Case.Answer;
                old.AnswerImage = temp.Case.AnswerImage;
            }
            old.GroupId = temp.Case.GroupId;
            old.Image = (Session["DELETE_PHOTO"] != null && (bool)Session["DELETE_PHOTO"] ? null : (temp.Case.Image != null && temp.Case.Image != "" ? (string)temp.Case.Image : old.Image));
            Session["DELETE_PHOTO"] = null;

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

            foreach (var item in ca.CaseMakerDetail.CaseMaking.CaseReviewerDetails.ToList())
            {
                //List<Case> caseTemp = caseMakingRepository.GetCaseMakerDetail(x => x.Id == temp.Case.CaseMakerDetailId)
                //    .FirstOrDefault().CaseMaking.CaseMakerDetails.SelectMany(x => x.Cases).ToList();

                int skip = caseMakingRepository.GetCaseReviewerDetail(x => x.Id < item.Id && x.CaseMakingId == item.CaseMakingId).Sum(x => x.Count);

                //if (!caseTemp.Skip(skip).Take(item.Count).Select(x => x.Id).Contains(temp.Case.Id)) continue;
                int a = ca.CaseIndex();
                if (a < skip || a >= (skip + item.Count)) continue;

                content = content_ori;

                content = content.Replace("{TIPESOAL}", item.CaseMaking.CaseRole.Name.ToLower());
                content = content.Replace("{JENISSOAL}", item.CaseMaking.CaseType.Name.ToLower());
                content = content.Replace("{SERTIFIKASI}", item.CaseMaking.Course.Certification.Name.ToLower());
                content = content.Replace("{SUBJEKUJIAN}", item.CaseMaking.Course.Name.ToLower());
                content = content.Replace("{IDSOAL}", ca.Id.ToString());

                Notification n = new Notification
                {
                    From = CurrUser().Id.ToString(),
                    To = item.UserId.ToString(),
                    Subject = "Pembuatan Soal",
                    SendOn = DateTime.Now,
                    Content = content,
                };
                notificationRepository.Add(n);

                e.Content = content;

                SendEmail(item.User.Email, e);
                SendEmail(item.User.EmailIAI, e);
            }

            return ResponseJson("successAndRedirect", "Soal telah diubah", Url.Action("CaseMaking", "CaseMaking"));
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
            List<Case> cases = caseRepository.Get(x => x.Question.Contains(templistToken));
            foreach (var item in listToken)
            {
                cases = cases.Where(x => x.Question.Contains(item)).ToList();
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

                temp.CaseChoiceId = data.CaseChoiceId;
            }
            else
            {
                temp.Answer = data.Answer;
                temp.AnswerImage = data.AnswerImage;
            }

            caseRepository.Update(temp);

            return ResponseJson("successAndRedirect", "Soal telah berhasil diubah", Url.Action("Detail"));
        }

        public Expression<Func<Case, bool>> where(Expression<Func<Case, bool>> where)
        {
            return where;
        }

        [AuthorizeUser(Type = "Tutor|Reviewer")]
        public void SendEmail(string to, Email e)
        {
            if (to != null && to != "") e.Send(to);
        }

        [AuthorizeUser(Type = "Tutor")]
        public ActionResult Create(int id = -1)
        {
            Session["TEMP_PHOTO"] = null;

            int userId = CurrUser().Id;

            DateTime curr = DateTime.Now.Date;

            List<CaseMakerDetail> caseMakerDetails = caseMakingRepository.GetCaseMakerDetail(x =>
                x.User.Id == userId &&
                x.StartDate <= curr &&
                x.EndDate >= curr &&
                x.Cases.Count() < x.Count)
                .Where(x => x.StartDate <= DateTime.Now.Date)
                .Where(x => x.EndDate >= DateTime.Now.Date)
                .Distinct()
                .ToList();

            CreateViewModel data = new CreateViewModel
            {
                CaseRoles = caseMakerDetails.Select(x => x.CaseMaking.CaseRole).Distinct().ToList(),
                CaseTypes = caseMakerDetails.Select(x => x.CaseMaking.CaseType).Distinct().ToList(),
                Certifications = caseMakerDetails.Select(x => x.CaseMaking.Course.Certification).Distinct().ToList(),
                Courses = caseMakerDetails.Select(x => x.CaseMaking.Course).Distinct().ToList(),
                CaseDifficulties = caseDifficultyRepository.Get(),
                HasTask = caseMakerDetails.Count() > 0
            };

            if (Session["CASE_MAKING_STILL"] != null)
            {
                CreatePostViewModel temp = (CreatePostViewModel)Session["CASE_MAKING_STILL"];
                TempData["Course"] = temp.CourseId;
                TempData["Certification"] = courseRepository.Find(temp.CourseId).CertificationId;
                TempData["CaseRole"] = temp.CaseRoleId;
                TempData["CaseType"] = temp.CaseTypeId;

                Session["CASE_MAKING_STILL"] = null;
            }

            CaseMakerDetail d = caseMakingRepository.GetCaseMakerDetail(x => x.Id == id).FirstOrDefault();
            if (d != null)
            {
                TempData["Course"] = d.CaseMaking.CourseId;
                TempData["Certification"] = courseRepository.Find(d.CaseMaking.CourseId).CertificationId;
                TempData["CaseRole"] = d.CaseMaking.CaseRoleId;
                TempData["CaseType"] = d.CaseMaking.CaseTypeId;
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
                a = temp.Case.CaseChoices.ElementAt((int)temp.Case.CaseChoiceId);
            }
            else
            {
                temp.Case.CaseChoice = null;
                temp.Case.CaseChoices = new List<CaseChoice>();
            }

            temp.Case.CreatedDate = DateTime.Now;
            int user_id = CurrUser().Id;
            temp.Case.CaseMakerDetailId = caseMakingRepository.GetCaseMakerDetail(x => x.UserId == user_id)
                .Where(x => x.CaseMaking.CourseId == temp.CourseId)
                .Where(x => x.CaseMaking.CaseRoleId == temp.CaseRoleId)
                .Where(x => x.CaseMaking.CaseTypeId == temp.CaseTypeId)
                .Where(x => x.Count > x.Cases.Count())
                .Where(x => x.StartDate <= DateTime.Now.Date)
                .Where(x => x.EndDate >= DateTime.Now.Date)
                .FirstOrDefault()
                .Id;
            temp.Case.CaseChoiceId = null;
            temp.Case.Image = temp.Case.Image == null || temp.Case.Image == "" ? null : temp.Case.Image;

            caseRepository.Add(temp.Case);

            if (caseTypeRepository.Find(temp.CaseTypeId).Name.ToLower() == "pilihan ganda")
            {
                temp.Case.CaseChoiceId = temp.Case.CaseChoices.Where(x => x.Answer == a.Answer).FirstOrDefault().Id;

                caseRepository.Update(temp.Case);
            }

            int userId = CurrUser().Id;

            DateTime curr = DateTime.Now.Date;

            int count = caseMakingRepository.GetCaseMakerDetail(x =>
                x.User.Id == userId &&
                x.StartDate <= curr &&
                x.EndDate >= curr &&
                x.Cases.Count() < x.Count)
                .Distinct()
                .ToList()
                .Where(x => x.CaseMaking.CourseId == temp.CourseId &&
                x.CaseMaking.CaseRoleId == temp.CaseRoleId &&
                x.CaseMaking.CaseTypeId == temp.CaseTypeId)
                .Count();

            if (count > 0)
            {
                Session["CASE_MAKING_STILL"] = temp;
            }

            Email e = emailRepository.Find(1007).Clone();
            string content_ori = e.Content;
            string content = e.Content;

            foreach (var item in caseMakingRepository.GetCaseMakerDetail(x => x.Id == temp.Case.CaseMakerDetailId).FirstOrDefault().CaseMaking.CaseReviewerDetails.ToList())
            {
                //List<Case> caseTemp = caseMakingRepository.GetCaseMakerDetail(x => x.Id == temp.Case.CaseMakerDetailId)
                //    .FirstOrDefault().CaseMaking.CaseMakerDetails.SelectMany(x => x.Cases).ToList();

                int skip = caseMakingRepository.GetCaseReviewerDetail(x => x.Id < item.Id && x.CaseMakingId == item.CaseMakingId).Sum(x => x.Count);

                //if (!caseTemp.Skip(skip).Take(item.Count).Select(x => x.Id).Contains(temp.Case.Id)) continue;
                int idx = temp.Case.CaseIndex();
                if (idx < skip || idx >= (skip + item.Count)) continue;

                content = content_ori;

                content = content.Replace("{TIPESOAL}", item.CaseMaking.CaseRole.Name.ToLower());
                content = content.Replace("{JENISSOAL}", item.CaseMaking.CaseType.Name.ToLower());
                content = content.Replace("{SERTIFIKASI}", item.CaseMaking.Course.Certification.Name.ToLower());
                content = content.Replace("{SUBJEKUJIAN}", item.CaseMaking.Course.Name.ToLower());
                content = content.Replace("{IDSOAL}", temp.Case.Id.ToString());

                Notification n = new Notification
                {
                    From = CurrUser().Id.ToString(),
                    To = item.UserId.ToString(),
                    Subject = "Pembuatan Soal",
                    SendOn = DateTime.Now,
                    Content = content,
                };
                notificationRepository.Add(n);

                e.Content = content;

                SendEmail(item.User.Email, e);
                SendEmail(item.User.EmailIAI, e);
            }

            return ResponseJson("successAndRedirect", "Soal telah disimpan", Url.Action("Create"));
        }

        [AuthorizeUser(Type = "Reviewer")]
        public ActionResult Review(int id, int reviewerId)
        {
            var review = caseMakingRepository
                .GetCaseReviewerDetail(x => x.Id == reviewerId)
                .FirstOrDefault();
            var caseToReview = caseRepository.Find(id);

            var history = caseToReview.CaseHistories.OrderBy(x => x.Date).LastOrDefault();
            string notes = history == null ? "" : history.Notes;

            var data = new ReviewViewModel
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
            content = content.Replace("{STATUS}", caseReview.Status == 1 ? "diterima" : (caseReview.Status == -1 ? "ditolak" : "revisi"));

            Notification n = new Notification
            {
                From = CurrUser().Id.ToString(),
                To = c.CaseMakerDetail.UserId.ToString(),
                Subject = "Review Soal",
                SendOn = DateTime.Now,
                Content = content,
            };
            notificationRepository.Add(n);

            e.Content = content;

            SendEmail(c.CaseMakerDetail.User.EmailIAI, e);
            SendEmail(c.CaseMakerDetail.User.Email, e);

            return ResponseJson("successAndRedirect", "Review soal berhasil disimpan", Url.Action("CaseReviewDetail", "CaseMaking") + "?id=" + caseReview.CaseReviewerDetailId);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Tutor")]
        public ActionResult GetCaseMakingSpecification(CreatePostViewModel temp)
        {
            int userId = CurrUser().Id;

            DateTime curr = DateTime.Now.Date;

            List<CaseMakerDetail> caseMakerDetails_1 = caseMakingRepository.GetCaseMakerDetail(x =>
                x.User.Id == userId &&
                x.StartDate <= curr &&
                x.EndDate >= curr &&
                x.Cases.Count() < x.Count)
                .Distinct()
                .ToList();

            int certificationId = temp.CourseId == 0 ? 0 : courseRepository.Find(temp.CourseId).CertificationId;

            List<CaseMakerDetail> caseMakerDetails_2 = caseMakerDetails_1.Where(x =>
                (temp.CertificationId == 0 ? true : x.CaseMaking.Course.CertificationId == temp.CertificationId) &&
                (temp.CourseId == 0 ? true : x.CaseMaking.CourseId == temp.CourseId) &&
                (temp.CaseRoleId == 0 ? true : x.CaseMaking.CaseRoleId == temp.CaseRoleId) &&
                (temp.CaseTypeId == 0 ? true : x.CaseMaking.CaseTypeId == temp.CaseTypeId))
                .ToList();

            CreateViewModel data = new CreateViewModel
            {
                CaseRoles = caseMakerDetails_1.Where(x =>
                (temp.CertificationId == 0 ? true : x.CaseMaking.Course.CertificationId == temp.CertificationId) &&
                (temp.CourseId == 0 ? true : x.CaseMaking.CourseId == temp.CourseId) &&
                (temp.CaseTypeId == 0 ? true : x.CaseMaking.CaseTypeId == temp.CaseTypeId))
                .ToList().Select(x => x.CaseMaking.CaseRole).Distinct()
                    .Select(x => new CaseRole
                    {
                        Id = x.Id,
                        Name = x.Name
                    }).ToList(),
                CaseTypes = caseMakerDetails_1.Where(x =>
                (temp.CertificationId == 0 ? true : x.CaseMaking.Course.CertificationId == temp.CertificationId) &&
                (temp.CourseId == 0 ? true : x.CaseMaking.CourseId == temp.CourseId) &&
                (temp.CaseRoleId == 0 ? true : x.CaseMaking.CaseRoleId == temp.CaseRoleId))
                .ToList().Select(x => x.CaseMaking.CaseType).Distinct()
                    .Select(x => new CaseType
                    {
                        Id = x.Id,
                        Name = x.Name
                    }).ToList(),
                Certifications = caseMakerDetails_1.Where(x =>
                (temp.CourseId == 0 ? true : x.CaseMaking.CourseId == temp.CourseId) &&
                (temp.CaseRoleId == 0 ? true : x.CaseMaking.CaseRoleId == temp.CaseRoleId) &&
                (temp.CaseTypeId == 0 ? true : x.CaseMaking.CaseTypeId == temp.CaseTypeId))
                .ToList().Select(x => x.CaseMaking.Course.Certification).Distinct()
                    .Select(x => new Certification
                    {
                        Id = x.Id,
                        Name = x.Name
                    }).ToList(),
                Courses = caseMakerDetails_1.Where(x =>
                (temp.CertificationId == 0 ? true : x.CaseMaking.Course.CertificationId == temp.CertificationId) &&
                (temp.CaseRoleId == 0 ? true : x.CaseMaking.CaseRoleId == temp.CaseRoleId) &&
                (temp.CaseTypeId == 0 ? true : x.CaseMaking.CaseTypeId == temp.CaseTypeId))
                .ToList().Select(x => x.CaseMaking.Course).Distinct()
                    .Select(x => new Course
                    {
                        Id = x.Id,
                        Name = x.Name
                    }).ToList(),
                CaseDifficulties = caseDifficultyRepository.Get()
                    .Select(x => new CaseDifficulty
                    {
                        Id = x.Id,
                        Name = x.Name
                    }).ToList(),
                HasTask = caseMakerDetails_2.Count() > 0
            };

            return ResponseJson("success", JsonSerialize(data));
        }

        [AuthorizeUser(Type = "Tutor")]
        public ActionResult Revision(int id)
        {
            Session[Key.REVISION_CASE_ID] = id;

            return RedirectToAction("Edit");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin|Tutor")]
        public ActionResult GetCase(int id)
        {
            List<Case> cases = caseRepository.Get(y => y.Id == id).ToList();

            var c = (from x in cases
                     select new
                     {
                         x.Id,
                         Question = HttpUtility.HtmlDecode(x.Question),
                         Answer = HttpUtility.HtmlDecode(x.Answer),
                         x.AnswerImage,
                         x.CaseChoiceId,
                         x.Reference,
                         x.Image,
                         Group = x.Case2 == null ? null : x.Case2.CaseMakerDetail.CaseMaking.Course.Name + " - " + x.Case2.Id,
                         CaseType = x.CaseMakerDetail.CaseMaking.CaseType.Name,
                         SubMateri = x.SyllabusSubMaterial.Name,
                         Silabus = x.SyllabusSubMaterial.Syllabu.Name,
                         Materi = x.SyllabusSubMaterial.Syllabu.Material,
                         LevelPemahaman = x.SyllabusSubMaterial.Syllabu.UnderstandingLevel.Name,
                         Kesulitan = x.CaseDifficulty.Name,
                         Review = x.CaseReviews.Count() > 0 ? HttpUtility.HtmlDecode(x.CaseReviews.OrderBy(y => y.ReviewDate).LastOrDefault().Review) : "",
                         Status = x.CaseReviews.Count() > 0 ? x.CaseReviews.OrderBy(y => y.ReviewDate).LastOrDefault().Status : -5
                     }).FirstOrDefault();

            var t = (from x in cases.FirstOrDefault().CaseChoices
                     select new
                     {
                         x.Id,
                         Answer = HttpUtility.HtmlDecode(x.Answer),
                         x.AnswerImage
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
            List<Case> cases = caseRepository.Get(y => y.Id == id).ToList();

            var c = (from x in cases
                     select new
                     {
                         x.Id,
                         Question = HttpUtility.HtmlDecode(x.Question),
                         Answer = HttpUtility.HtmlDecode(x.Answer),
                         x.CaseChoiceId,
                         x.Reference,
                         x.Image,
                         x.AnswerImage,
                         CaseType = x.CaseMakerDetail.CaseMaking.CaseType.Name,
                         SubMateri = x.SyllabusSubMaterial.Id,
                         Silabus = x.SyllabusSubMaterial.Syllabu.Id,
                         Materi = x.SyllabusSubMaterial.Syllabu.Material,
                         LevelPemahaman = x.SyllabusSubMaterial.Syllabu.UnderstandingLevel.Name,
                         Kesulitan = x.CaseDifficulty.Id,
                         Group = x.GroupId,
                         Review = x.CaseReviews.Count() > 0 ? HttpUtility.HtmlDecode(x.CaseReviews.OrderBy(y => y.ReviewDate).LastOrDefault().Review) : "",
                         Status = x.CaseReviews.Count() > 0 ? x.CaseReviews.OrderBy(y => y.ReviewDate).LastOrDefault().Status : -5
                     }).FirstOrDefault();

            var s = (from x in cases.FirstOrDefault().CaseMakerDetail.CaseMaking.Course.Syllabus
                     select new
                     {
                         x.Id,
                         x.Name
                     }).ToList();

            var t = (from x in cases.FirstOrDefault().CaseChoices
                     select new
                     {
                         x.Id,
                         Answer = HttpUtility.HtmlDecode(x.Answer),
                         x.AnswerImage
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
            List<Course> temp = caseMakingRepository.GetCaseMakerDetail(x => x.UserId == CurrUser().Id)
                .Where(x => x.Count > x.Cases.Count())
                .Where(x => x.CaseMaking.Course.CertificationId == id)
                .Select(x => x.CaseMaking.Course)
                .Distinct()
                .Select(x => new Course
                {
                    Id = x.Id,
                    Name = x.Name
                })
                .ToList();

            return ResponseJson("success", JsonSerialize(temp));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Tutor")]
        public ActionResult GetByCourse(int id)
        {
            List<CaseRole> temp = caseMakingRepository.GetCaseMakerDetail(x => x.UserId == CurrUser().Id)
                .Where(x => x.Count > x.Cases.Count())
                .Where(x => x.CaseMaking.CourseId == id)
                .Select(x => x.CaseMaking.CaseRole)
                .Distinct()
                .Select(x => new CaseRole
                {
                    Id = x.Id,
                    Name = x.Name,
                })
                .ToList();

            return ResponseJson("success", JsonSerialize(temp));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Tutor")]
        public ActionResult GetByCaseRole(int id, int roleId)
        {
            List<CaseType> temp = caseMakingRepository.GetCaseMakerDetail(x => x.Id == CurrUser().Id)
                    .Where(x => x.Count > x.Cases.Count())
                   .Where(x => x.CaseMaking.CourseId == id)
                   .Where(x => x.CaseMaking.CaseRoleId == roleId)
                   .Select(x => x.CaseMaking.CaseType)
                   .Distinct()
                   .Select(x => new CaseType
                   {
                       Id = x.Id,
                       Name = x.Name,
                   })
                   .ToList();

            return ResponseJson("success", JsonSerialize(temp));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Tutor")]
        public ActionResult GetByCaseMakerDetail(int id)
        {
            List<Case> cases = caseMakingRepository.GetCaseMakerDetail(x => x.Id == id).FirstOrDefault().Cases.Where(x => x.CaseReviews.Count() <= 0 ||
                            (x.CaseStatus() != CaseStatusDesc.Diterima.ToString() &&
                            x.CaseReviews.Count() > 0 && x.CaseReviews.LastOrDefault().ReviewDate.Date.AddDays(14) >= DateTime.Now.Date))
                            .Select(x => new Case
                            {
                                Id = x.Id
                            }).OrderBy(x => x.Id).ToList();

            return ResponseJson("success", JsonSerialize(cases));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Tutor")]
        public ActionResult GetCaseGroup(int CourseId = 0, int CaseRoleId = 0, int CaseTypeId = 0, int CaseDifficultyId = 0)
        {
            var cases = caseRepository.Get(x => x.CaseMakerDetail.CaseMaking.CourseId == CourseId &&
                                                    x.CaseMakerDetail.CaseMaking.CaseRoleId == CaseRoleId &&
                                                    x.CaseMakerDetail.CaseMaking.CaseTypeId == CaseTypeId &&
                                                    x.CaseDifficultyId == CaseDifficultyId)
                                             .Select(x => new
                                             {
                                                 x.Id,
                                                 Name = x.CaseMakerDetail.CaseMaking.Course.Name + " - " + x.Id
                                             });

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
            CaseDifficultyId = CaseDifficultyId == 0 ? c.CaseDifficultyId : CaseDifficultyId;

            var cases = caseRepository.Get(x => x.CaseMakerDetail.CaseMaking.CourseId == CourseId &&
                                                    x.CaseMakerDetail.CaseMaking.CaseRoleId == CaseRoleId &&
                                                    x.CaseMakerDetail.CaseMaking.CaseTypeId == CaseTypeId &&
                                                    x.CaseDifficultyId == CaseDifficultyId &&
                                                    x.Id != CaseId)
                                             .Select(x => new
                                             {
                                                 x.Id,
                                                 Name = x.CaseMakerDetail.CaseMaking.Course.Name + " - " + x.Id
                                             });

            return ResponseJson("select", JsonSerialize(cases));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Tutor|Admin")]
        public void DeleteImage(int id)
        {
            if (id < 0)
            {
                Session["TEMP_PHOTO"] = null;
            }
            else
            {
                Session["DELETE_PHOTO"] = true;
            }
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult Expire()
        {
            if (Session[Key.CASE_EXPIRE_SETTING_IDS] != null)
            {
                Dictionary<string, bool> Ids = (Dictionary<string, bool>)Session[Key.CASE_EXPIRE_SETTING_IDS];

                //var selectedIds = Ids.Where(x => x.Value).Select(x => Int32.Parse(x.Key.ToString().Split('#').First()))
                //    .ToDictionary(x => x, x => true);

                var temp = Ids.Where(x => x.Value)
                    .Select(x => new
                    {
                        CourseId = Int32.Parse(x.Key.ToString().Split('#').ElementAt(0)),
                        CaseRoleId = Int32.Parse(x.Key.ToString().Split('#').ElementAt(1)),
                        CaseTypeId = (short)Int32.Parse(x.Key.ToString().Split('#').ElementAt(2)),
                        CaseDifficultyId = (short)Int32.Parse(x.Key.ToString().Split('#').ElementAt(3))
                    }).Distinct().ToList();

                ExpireViewModel viewModel = new ExpireViewModel()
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
                    cm.CaseMakerDetails = caseMakingRepository.GetCaseMakerDetail(x => x.CaseMaking.CourseId == item.CourseId
                                                                                            && x.CaseMaking.CaseTypeId == item.CaseTypeId
                                                                                            && x.CaseMaking.CaseRoleId == item.CaseRoleId).ToList();

                    List<Case> cases = cm.CaseMakerDetails.SelectMany(x => x.Cases).Where(x => x.CaseDifficultyId == item.CaseDifficultyId
                                                                && x.CaseReviews.Count() > 0
                                                                && x.CaseStatus() == Enums.CaseStatusDesc.Diterima.ToString()).ToList();
                    viewModel.Cases.Add(cases);
                    viewModel.CaseHeaders.Add(cm);
                }

                //foreach (var item in Ids.Where(x => x.Value).Select(x => x.Key).ToList())
                //{
                //    string s = item.ToString().Split('#').ElementAt(1);
                //    string e = item.ToString().Split('#').ElementAt(2);

                //    List<Case> temps = caseHeaders
                //        .SelectMany(x => x.CaseMakerDetails)
                //        .SelectMany(x => x.Cases).ToList();

                //    List<Case> temp = caseHeaders
                //        .SelectMany(x => x.CaseMakerDetails)
                //        .SelectMany(x => x.Cases)
                //        .Where(x => (x.EfectiveEndDate.HasValue ? x.EfectiveEndDate.Value.ToString() : "") == e && (x.EfectiveStartDate.HasValue ? x.EfectiveStartDate.Value.ToString() : "") == s)
                //        .Where(x => x.CaseReviews.Count() > 0 && x.CaseStatus() == CaseStatusDesc.Diterima.ToString())
                //        .ToList();
                //    viewModel.Cases.Add(temp);
                //}

                return View(viewModel);
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Expire(Case[] Cases)
        {
            foreach (var cs in Cases)
            {
                Case currentCase = caseRepository.Find(cs.Id);

                if (cs.EfectiveStartDate != null)
                {
                    currentCase.EfectiveStartDate = cs.EfectiveStartDate;
                    currentCase.EfectiveEndDate = cs.EfectiveEndDate;

                    if (cs.ExpiredDate != null && cs.Duration != null)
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
            return ResponseJson("successAndRedirect", "Pengaturan kadaluarsa soal telah disimpan", Url.Action("Index"));
        }
    }
}