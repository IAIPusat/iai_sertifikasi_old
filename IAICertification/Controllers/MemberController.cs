using IAICertification.ActionFilters;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.Member;
using IAICertification.WebServices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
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
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public async Task<ActionResult> GetMemberByEmail(string email)
        {
            Member member = await memberWebService.GetMember(Request, email);

            return ResponseJson("success", JsonSerialize(member));
        }

        [AuthorizeUser(Type = "Admin")]
        public async Task<ActionResult> Index()
        {
            List<string> memberIds = examScheduleRegistrationRepository.Get().Select(x => x.MemberId).Distinct().ToList();

            IndexViewModel data = new IndexViewModel();
            data.Members = new List<Member>();
            foreach (var item in memberIds)
            {
                data.Members.Add(await memberWebService.GetMember(Request, item));
            }

            return View(data);
        }

        [AuthorizeUser(Type = "Admin")]
        public async Task<ActionResult> Detail(string id)
        {
            DetailViewModel data = new DetailViewModel
            {
                Member = await memberWebService.GetMember(Request, id),
                ExamScheduleRegistrations = examScheduleRegistrationRepository.Get(x => x.MemberId == id).SelectMany(x => x.ExamScheduleRegistrationDetails)
                                            .Where(x => x.Yudisiums.Count() > 0 && x.Yudisiums.LastOrDefault().Approved == 1)
                                            .ToList()
            };

            return View(data);
        }

        public new ActionResult Profile()
        {
            return Redirect("http://iailounge.iaiglobal.or.id/Anggota/ProfilAnggota");
        }
    }
}