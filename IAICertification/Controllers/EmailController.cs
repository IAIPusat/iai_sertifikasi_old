using IAICertification.ActionFilters;
using IAICertification.Models;
using IAICertification.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace IAICertification.Controllers
{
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
            ViewBag.Emails = emailRepository.Get();

            return View();
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult Edit(int Id)
        {
            ViewBag.Email = emailRepository.Find(Id);

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Edit(Email data)
        {
            Email email = emailRepository.Find(data.Id);
            email.Name = data.Name;
            email.Content = data.Content;

            emailRepository.Update(email);

            return ResponseJson("successAndRedirect", "Email berhasil diubah", Url.Action("Index"));
        }
    }
}