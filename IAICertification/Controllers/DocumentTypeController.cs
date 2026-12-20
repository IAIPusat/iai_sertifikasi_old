// IAICertification, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null
// IAICertification.Controllers.DocumentTypeController
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Controllers;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.DocumentType;

public class DocumentTypeController : BaseController
{
	private DocumentTypeRepository documentTypeRepository;

	public DocumentTypeController()
	{
		documentTypeRepository = DocumentTypeRepository.GetInstance();
	}

	[AuthorizeUser(Type = "Admin")]
	public ActionResult Index()
	{
		IndexViewModel data = new IndexViewModel
		{
			DocumentTypes = documentTypeRepository.Get()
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
			base.Session[Key.DOCUMENT_TYPE_IDS] = data.Ids.Where((KeyValuePair<int, bool> t) => t.Value).ToDictionary((KeyValuePair<int, bool> t) => t.Key, (KeyValuePair<int, bool> t) => t.Value);
			return ResponseJson("redirect", base.Url.Action("Edit"));
		}
		return ResponseJson("redirect", base.Url.Action("Index"));
	}

	[AuthorizeUser(Type = "Admin")]
	public ActionResult Create()
	{
		return View();
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Admin")]
	public ActionResult Create(DocumentType data)
	{
		if (IsExists(data.Name))
		{
			return ResponseJson("error", "Dokumen " + data.Name + " sudah ada");
		}
		documentTypeRepository.Add(data);
		return ResponseJson("successAndRedirect", "Dokumen telah disimpan", base.Url.Action("Index"));
	}

	[AuthorizeUser(Type = "Admin")]
	public bool IsExists(string name, int id = -1)
	{
		return documentTypeRepository.Get((DocumentType x) => x.Name == name && ((id == -1) ? true : (x.Id != id))).Count() > 0;
	}

	[AuthorizeUser(Type = "Admin")]
	public ActionResult Edit()
	{
		if (base.Session[Key.DOCUMENT_TYPE_IDS] != null)
		{
			Dictionary<int, bool> ids = (Dictionary<int, bool>)base.Session[Key.DOCUMENT_TYPE_IDS];
			IndexViewModel data = new IndexViewModel
			{
				DocumentTypes = documentTypeRepository.Get(ids.Select((KeyValuePair<int, bool> x) => x.Key).ToList())
			};
			return View(data);
		}
		return RedirectToAction("Index");
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Admin")]
	public ActionResult Edit(DocumentType data)
	{
		if (IsExists(data.Name, data.Id))
		{
			return ResponseJson("error", "Dokumen " + data.Name + " sudah ada");
		}
		DocumentType documentType = documentTypeRepository.Find(data.Id);
		documentType.Description = data.Description;
		documentType.Name = data.Name;
		documentTypeRepository.Update(documentType);
		return ResponseJson("successAndRedirect", "Dokumen telah diubah", base.Url.Action("Index"));
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[AuthorizeUser(Type = "Admin")]
	public ActionResult Delete(IndexViewModel data)
	{
		int error = 0;
		if (base.ModelState.IsValid && data.Ids.Where((KeyValuePair<int, bool> t) => t.Value).Count() > 0)
		{
			Dictionary<int, bool> ids = data.Ids.Where((KeyValuePair<int, bool> t) => t.Value).ToDictionary((KeyValuePair<int, bool> t) => t.Key, (KeyValuePair<int, bool> t) => t.Value);
			foreach (KeyValuePair<int, bool> item in ids)
			{
				error = ((error == 0) ? documentTypeRepository.Delete(documentTypeRepository.Find(item.Key)) : error);
			}
		}
		if (error == 0)
		{
			return ResponseJson("successAndRedirect", "Dokumen telah dihapus", base.Url.Action("Index"));
		}
		return ResponseJson("warningAndRedirect", "Beberapa dokumen tidak dapat dihapus karena sedang digunakan", base.Url.Action("Index"));
	}
}
