using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Extensions;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.Document;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;

namespace IAICertification.Controllers
{
    public class DocumentController : BaseController
    {
        private CertificationRepository certificationRepository;
        private DocumentRepository documentRepository;
        private EmailRepository emailRepository;
        private NotificationRepository notificationRepository;
        private DocumentTypeRepository documentTypeRepository;

        public DocumentController()
        {
            certificationRepository = CertificationRepository.GetInstance();
            documentRepository = DocumentRepository.GetInstance();
            emailRepository = EmailRepository.GetInstance();
            notificationRepository = NotificationRepository.GetInstance();
            documentTypeRepository = DocumentTypeRepository.GetInstance();
        }

        [AuthorizeUser(Type = "Admin")]
        public async Task<ActionResult> Verification()
        {
            VerificationViewModel data = new VerificationViewModel
            {
                Certifications = certificationRepository.GetActive(),
                Statuses = new Dictionary<int, String>()
                            {
                                { 1, "Diterima" },
                                { -1, "Ditolak" },
                                { -2, "Belum DiVerifikasi" }
                },
                Request = Request
            };

            SearchDocumentViewModel temp;
            if ((temp = (SearchDocumentViewModel)Session[Key.SEARCH_DOCUMENT]) != null)
            {
                data.Documents = documentRepository.Get(x => 
                    (temp.CertificationId == 0 ? true : x.CertificationId == temp.CertificationId)
                    && (temp.StatusId == 0 ? true :
                            temp.StatusId == -2 ? x.DocumentVerifications.Count() == 0 :
                                x.DocumentVerifications.Count() > 0 && x.DocumentVerifications.OrderByDescending(y => y.Date).FirstOrDefault().Approved == temp.StatusId)).ToList();

                TempData["Certification"] = temp.CertificationId;
                TempData["Status"] = temp.StatusId;

                Session[Key.SEARCH_DOCUMENT] = null;

                data.Members = new List<Member>();
                foreach (var item in data.Documents.ToList())
                {
                    data.Members.Add(await data.GetMemberIn(item.MemberId));
                }
            }

            return View(data);
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult SearchDocument(SearchDocumentViewModel data)
        {
            Session[Key.SEARCH_DOCUMENT] = data;

            return RedirectToAction("Verification");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Verification(VerificationPostViewModel data)
        {
            User u = (User)Session[Key.ADMIN];

            DocumentVerification documentVerification = new DocumentVerification
            {
                Approved = data.Status,
                Date = DateTime.Now,
                Description = data.Description,
                UserId = u.Id,
            };

            documentRepository.AddVerification(documentVerification);

            Dictionary<string, string> forEmail = new Dictionary<string, string>();

            foreach (var item in data.Ids.Where(x => x.Value))
            {
                Document d = documentRepository.Find(item.Key);
                d.DocumentVerifications.Add(documentVerification);
                documentRepository.Update(d);

                if (forEmail.ContainsKey(d.MemberId))
                {
                    forEmail[d.MemberId] = forEmail[d.MemberId] + ", " + d.DocumentType.Name.ToLower();
                }
                else
                {
                    forEmail.Add(d.MemberId, d.DocumentType.Name);
                }
                //documentVerification.Documents.Add(documentVerificationRepository.FindDocument(item.Key));
            }

            Email e = emailRepository.Find(1014).Clone();
            string content_ori = e.Content;
            string content = e.Content;

            foreach (var item in forEmail)
            {
                content = content_ori;

                content = content.Replace("{DOKUMEN}", item.Value);
                content = content.Replace("{NOTES}", documentVerification.Description);
                content = content.Replace("{STATUS}", data.Status == 1 ? "diterima" : "ditolak");

                Notification n = new Notification
                {
                    From = u.Id == 0 ? u.EmailIAI : u.Id.ToString(),
                    To = item.Key,
                    Subject = "Status Penerimaan Dokumen",
                    SendOn = DateTime.Now,
                    Content = content,
                };
                notificationRepository.Add(n);

                e.Content = content;

                SendEmail(item.Key, e);
            }

            //documentRepository.SaveChanges();

            return ResponseJson("successAndRedirect", "Verifikasi dokumen telah disimpan", Url.Action("Verification"));
        }

        [AuthorizeUser(Type = "Member")]
        public ActionResult Upload(FormCollection data)
        {
            Member u = (Member)Session[Key.USER];

            if (u == null)
            {
                throw new Exception("Not Ok");
            }

            if (Request.Files["file"].FileName != "")
            {
                if (Request.Files["file"].ContentLength >= 4194304)
                {
                    return ResponseJson("error", "Ukuran file melebihi 4 MB");
                }

                string PATH = AppDomain.CurrentDomain.BaseDirectory + "/../Files/";
                string filename = Guid.NewGuid().ToString() + Path.GetExtension(Request.Files["file"].FileName);
                string filePath = Path.Combine(PATH, filename);
                Request.Files["file"].SaveAs(filePath);

                Document temp = documentRepository.Get()
                    .Where(x => x.MemberId == u.Id)
                    .Where(x => x.CertificationId == int.Parse(data["certification"]))
                    .Where(x => x.DocumentTypeId == int.Parse(data["typeId"]))
                    .FirstOrDefault();

                var newDoc = new Document();
                if (temp == null)
                {
                    newDoc = new Document();
                    newDoc.DocumentTypeId = int.Parse(data["typeId"]);
                    newDoc.MemberId = u.Id; // TODO: change with auth
                    newDoc.Path = filename;
                    newDoc.UploadedDate = DateTime.Now;
                    newDoc.CertificationId = int.Parse(data["certification"]);
                    documentRepository.Add(newDoc);
                }
                else
                {
                    newDoc = documentRepository.Find(temp.Id);
                    newDoc.Path = filename;
                    newDoc.UploadedDate = DateTime.Now;
                    documentRepository.Update(newDoc);
                }

                return ResponseJson("success", filename);
            }
            throw new Exception("Not Ok");
        }

        [AuthorizeUser(Type = "Admin")]
        public void SendEmail(string to, Email e)
        {
            if (to != null && to != "")
            {
                e.Send(to);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Member")]
        public ActionResult Eligible(int id)
        {
            Member u = (Member)Session[Key.USER];
            string memberId = u.Id;

            int exists = documentRepository.Get(x =>
                x.CertificationId == id && x.MemberId == memberId)
                .Select(x => x.DocumentTypeId)
                .Distinct().Count();

            int all = documentTypeRepository.Get(x =>
                x.Certifications.Where(y => y.Id == id).Count() > 0).Count();

            if (exists >= all)
                return ResponseJson("success", "Dokumen sudah lengkap");
            else
                return ResponseJson("error", "Dokumen belum lengkap");
        }
    }
}