using IAICertification.ActionFilters;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.Member;
using IAICertification.WebServices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace IAICertification.Controllers
{
    public class MemberController : BaseController
    {
        private ExamScheduleRegistrationRepository examScheduleRegistrationRepository;
        private MemberWebService memberWebService;

        public MemberController()
        {
            examScheduleRegistrationRepository = ExamScheduleRegistrationRepository.GetInstance();
            memberWebService = MemberWebService.GetInstance();
        }

        public ActionResult Member()
        {
            return RedirectToAction("Member", "Auth");
        }

        [HttpPost]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult GetMemberByEmail(string email)
        {
            Member member = memberWebService.GetMember(Request, email);

            return ResponseJson("success", JsonSerialize(member));
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult Index()
        {
            List<string> memberIds = examScheduleRegistrationRepository.Get().Select(x => x.MemberId).Distinct().ToList();

            IndexViewModel data = new IndexViewModel();
            data.Members = new List<Member>();
            foreach (var item in memberIds)
            {
                data.Members.Add(memberWebService.GetMember(Request, item));
            }

            return View(data);
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult Detail(string id)
        {
            DetailViewModel data = new DetailViewModel
            {
                Member = memberWebService.GetMember(Request, id),
                ExamScheduleRegistrations = examScheduleRegistrationRepository.Get(x => x.MemberId == id).LastOrDefault().ExamScheduleRegistrationDetails.ToList()
            };

            return View(data);
        }

        public new ActionResult Profile()
        {
            return Redirect("http://testlounge.iaiglobal.or.id:8083/Anggota/ProfilAnggota");
        }
    }
}