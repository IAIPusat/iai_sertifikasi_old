using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using IAICertification.ActionFilters;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.Member;
using IAICertification.WebServices;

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
			return ResponseJson("success", JsonSerialize(await memberWebService.GetMember(base.Request, email)));
		}

		[AuthorizeUser(Type = "Admin")]
		public async Task<ActionResult> Index()
		{
			List<string> memberIds = (from x in examScheduleRegistrationRepository.Get()
									  select x.MemberId).Distinct().ToList();
			IndexViewModel data = new IndexViewModel
			{
				Members = new List<Member>()
			};
			foreach (string item in memberIds)
			{
				List<Member> members = data.Members;
				members.Add(await memberWebService.GetMember(base.Request, item));
			}
			return View(data);
		}

		[AuthorizeUser(Type = "Admin")]
		public async Task<ActionResult> Detail(string id)
		{
			DetailViewModel detailViewModel = new DetailViewModel();
			DetailViewModel detailViewModel2 = detailViewModel;
			detailViewModel2.Member = await memberWebService.GetMember(base.Request, id);
			detailViewModel.ExamScheduleRegistrations = examScheduleRegistrationRepository.Get((ExamScheduleRegistration x) => x.MemberId == id).SelectMany((ExamScheduleRegistration x) => x.ExamScheduleRegistrationDetails).ToList();
			return View(detailViewModel);
		}

		public new ActionResult Profile()
		{
			return Redirect("http://iailounge.iaiglobal.or.id/Anggota/ProfilAnggota");
		}
	}
}