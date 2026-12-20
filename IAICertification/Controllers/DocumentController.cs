// IAICertification, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null
// IAICertification.Controllers.DocumentController
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Controllers;
using IAICertification.Extensions;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.Document;
using IAICertification.WebServices;

namespace IAICertification.Controllers
{
	public class DocumentController : BaseController
	{
		private CertificationRepository certificationRepository;

		private ExamScheduleRegistrationRepository examScheduleRegistrationRepository;

		private DocumentRepository documentRepository;

		private EmailRepository emailRepository;

		private NotificationRepository notificationRepository;

		private DocumentTypeRepository documentTypeRepository;

		private MemberWebService memberWebService;

		public DocumentController()
		{
			certificationRepository = CertificationRepository.GetInstance();
			examScheduleRegistrationRepository = ExamScheduleRegistrationRepository.GetInstance();
			documentRepository = DocumentRepository.GetInstance();
			emailRepository = EmailRepository.GetInstance();
			notificationRepository = NotificationRepository.GetInstance();
			documentTypeRepository = DocumentTypeRepository.GetInstance();
			memberWebService = MemberWebService.GetInstance();
		}

		[AuthorizeUser(Type = "Admin")]
		public async Task<ActionResult> Verification()
		{
			if (base.Request.QueryString["action"] == null)
			{
				base.Session[Key.SEARCH_DOCUMENT] = null;
			}
			int page = 0;
			int.TryParse(base.Request.QueryString["page"], out page);
			VerificationViewModel data = new VerificationViewModel
			{
				Certifications = certificationRepository.GetActive(),
				Statuses = new Dictionary<int, string>
			{
				{ 1, "Diterima" },
				{ -1, "Ditolak" },
				{ -2, "Belum DiVerifikasi" }
			},
				Request = base.Request
			};
			SearchDocumentViewModel temp;
			if ((temp = (SearchDocumentViewModel)base.Session[Key.SEARCH_DOCUMENT]) != null)
			{
				List<Document> documents = documentRepository.Get((Document x) => ((temp.Keyword == null || temp.Keyword == "") ? true : x.MemberId.ToLower().Contains(temp.Keyword.ToLower())) && ((temp.CertificationId == 0) ? true : (x.CertificationId == (int?)temp.CertificationId)) && ((temp.StatusId == 0) ? true : ((temp.StatusId == -2) ? (x.DocumentVerifications.Count() == 0) : (x.DocumentVerifications.Count() > 0 && x.DocumentVerifications.OrderByDescending((DocumentVerification y) => y.Date).FirstOrDefault().Approved == temp.StatusId))));
				data.CurrentPage = page;
				data.TotalCount = documents.Count();
				data.Documents = documents.Skip(page * 10).Take(10).ToList();
				base.TempData["Certification"] = temp.CertificationId;
				base.TempData["Status"] = temp.StatusId;
				base.TempData["Keyword"] = temp.Keyword;
				data.Members = new List<Member>();
				foreach (Document item in data.Documents.ToList())
				{
					List<Member> members = data.Members;
					members.Add(await data.GetMemberIn(item.MemberId));
				}
			}
			return View(data);
		}

		[AuthorizeUser(Type = "Admin")]
		public ActionResult SearchDocument(SearchDocumentViewModel data)
		{
			base.Session[Key.SEARCH_DOCUMENT] = data;
			return Redirect("/Document/Verification?action=search");
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public async Task<ActionResult> Verification(VerificationPostViewModel data)
		{
			User u = (User)base.Session[Key.ADMIN];
			DocumentVerification documentVerification = new DocumentVerification
			{
				Approved = data.Status,
				Date = DateTime.Now,
				Description = data.Description,
				UserId = u.Id
			};
			documentRepository.AddVerification(documentVerification);
			Dictionary<string, List<Document>> forEmail = new Dictionary<string, List<Document>>();
			foreach (KeyValuePair<int, bool> item in data.Ids.Where((KeyValuePair<int, bool> x) => x.Value))
			{
				Document d = documentRepository.Find(item.Key);
				d.DocumentVerifications.Add(documentVerification);
				documentRepository.Update(d);
				if (forEmail.ContainsKey(d.MemberId))
				{
					forEmail[d.MemberId].Add(d);
					continue;
				}
				List<Document> list = new List<Document> { d };
				forEmail.Add(d.MemberId, list);
			}
			Email e = emailRepository.Find(1014).Clone();
			string content_ori = e.Content;
			_ = e.Content;
			foreach (KeyValuePair<string, List<Document>> item2 in forEmail)
			{
				List<int?> certifications = item2.Value.Select((Document x) => x.CertificationId).ToList();
				foreach (int? detail in certifications)
				{
					string content6 = content_ori;
					string documents = (from x in item2.Value
										where x.CertificationId == detail
										select x.DocumentType.Name).Aggregate((string i, string j) => i + ", " + j);
					content6 = content6.Replace("{DOKUMEN}", documents);
					content6 = content6.Replace("{NOTES}", documentVerification.Description);
					content6 = content6.Replace("{SERTIFIKASI}", item2.Value.Where((Document x) => x.CertificationId == detail).FirstOrDefault().Certification.Name);
					content6 = content6.Replace("{STATUS}", (data.Status == 1) ? "diterima" : "ditolak");
					Member member = await memberWebService.GetMember(base.Request, item2.Key);
					content6 = content6.Replace("{PESERTA}", (member == null) ? item2.Key : member.Name);
					Notification k = new Notification
					{
						From = ((u.Id == 0) ? u.EmailIAI : u.Id.ToString()),
						To = item2.Key,
						Subject = "Status Penerimaan Dokumen",
						SendOn = DateTime.Now,
						Content = content6
					};
					notificationRepository.Add(k);
					e.Content = content6;
					SendEmail(item2.Key, e);
				}
			}
			return ResponseJson("successAndRedirect", "Verifikasi dokumen telah disimpan", base.Request.UrlReferrer.PathAndQuery);
		}

		[AuthorizeUser(Type = "Member")]
		public ActionResult Upload(FormCollection data)
		{
			Member u = (Member)base.Session[Key.MEMBER];
			if (u == null)
			{
				throw new Exception("Not Ok");
			}
			if (base.Request.Files["file"].FileName != "")
			{
				if (base.Request.Files["file"].ContentLength >= 4194304)
				{
					return ResponseJson("error", "Ukuran file melebihi 4 MB");
				}
				string PATH = AppDomain.CurrentDomain.BaseDirectory + "/../Files/";
				string filename = Guid.NewGuid().ToString() + Path.GetExtension(base.Request.Files["file"].FileName);
				string filePath = Path.Combine(PATH, filename);
				base.Request.Files["file"].SaveAs(filePath);
				Document temp = (from x in documentRepository.Get()
								 where x.MemberId == u.Id
								 where x.CertificationId == int.Parse(data["certification"])
								 where x.DocumentTypeId == int.Parse(data["typeId"])
								 select x).FirstOrDefault();
				Document newDoc = new Document();
				if (temp == null)
				{
					newDoc = new Document();
					newDoc.DocumentTypeId = int.Parse(data["typeId"]);
					newDoc.MemberId = u.Id;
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

		[AuthorizeUser(Type = "Member")]
		public ActionResult UploadById(FormCollection data)
		{
			Member u = (Member)base.Session[Key.MEMBER];
			if (u == null)
			{
				throw new Exception("Not Ok");
			}
			if (base.Request.Files["file"].FileName != "")
			{
				if (base.Request.Files["file"].ContentLength >= 4194304)
				{
					return ResponseJson("error", "Ukuran file melebihi 4 MB");
				}
				string PATH = AppDomain.CurrentDomain.BaseDirectory + "/../Files/";
				string filename = Guid.NewGuid().ToString() + Path.GetExtension(base.Request.Files["file"].FileName);
				string filePath = Path.Combine(PATH, filename);
				base.Request.Files["file"].SaveAs(filePath);
				Document temp = documentRepository.Find(int.Parse(data["Id"]));
				Document newDoc = new Document();
				if (temp == null)
				{
					newDoc = new Document();
					newDoc.DocumentTypeId = int.Parse(data["typeId"]);
					newDoc.MemberId = u.Id;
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
			Member u = (Member)base.Session[Key.MEMBER];
			string memberId = u.Id;
			int exists = (from x in documentRepository.Get((Document x) => x.CertificationId == (int?)id && x.MemberId == memberId)
						  select x.DocumentTypeId).Distinct().Count();
			int all = documentTypeRepository.Get((DocumentType x) => x.Certifications.Where((Certification y) => y.Id == id).Count() > 0).Count();
			if (exists >= all)
			{
				return ResponseJson("success", "Dokumen sudah lengkap");
			}
			return ResponseJson("error", "Dokumen belum lengkap");
		}

		[AuthorizeUser(Type = "Member")]
		public ActionResult Index(int registrationDetailId)
		{
			Member u = (Member)base.Session[Key.MEMBER];
			string memberId = examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.Id == registrationDetailId).FirstOrDefault()?.ExamScheduleRegistration?.MemberId;
			if (memberId != u.EmailIAI)
			{
				return View(new IndexViewModel());
			}
			List<Document> documents = examScheduleRegistrationRepository.GetRegistrationDetails((ExamScheduleRegistrationDetail x) => x.Id == registrationDetailId).SelectMany((ExamScheduleRegistrationDetail x) => x.ExamScheduleLocation.ExamSchedule.Course.Certification.Documents.Where((Document y) => y.MemberId == x.ExamScheduleRegistration.MemberId)).ToList();
			return View(new IndexViewModel
			{
				Documents = documents
			});
		}
	}
}