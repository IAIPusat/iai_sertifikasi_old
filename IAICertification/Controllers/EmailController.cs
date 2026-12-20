// IAICertification, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null
// IAICertification.Controllers.EmailController
using System.Web.Mvc;
using IAICertification.ActionFilters;
using IAICertification.Controllers;
using IAICertification.Models;
using IAICertification.Repositories;

public class EmailController : BaseController
{
	private EmailRepository emailRepository;

	public EmailController()
	{
		emailRepository = EmailRepository.GetInstance();
	}

	[AuthorizeUser(Type = "Admin")]
	public ActionResult Index()
	{
		base.ViewBag.Emails = emailRepository.Get();
		return View();
	}

	[AuthorizeUser(Type = "Admin")]
	public ActionResult Edit(int Id)
	{
		base.ViewBag.Email = emailRepository.Find(Id);
		return View();
	}

	[HttpPost]
	[AuthorizeUser(Type = "Admin")]
	[ValidateAntiForgeryToken]
	public ActionResult Edit(Email data)
	{
		Email email = emailRepository.Find(data.Id);
		email.Name = data.Name;
		email.Content = data.Content;
		emailRepository.Update(email);
		return ResponseJson("successAndRedirect", "Email berhasil diubah", base.Url.Action("Index"));
	}
}
