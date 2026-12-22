using System.Collections.Generic;
using System.Linq;
using System;
using System.Web;
using IAICertification.Models;
using IAICertification.Repositories;

namespace IAICertification.ViewModels.ExamSchedule
{

	public class DetailLocationViewModel
	{
		private CertificationRepository certificationRepository;

		private MembershipStatusRepository membershipStatusRepository;

		public ExamScheduleLocation ExamScheduleLocation { get; set; }

		public HttpRequestBase Request { get; set; }

		public List<IAICertification.Models.Member> Members { get; set; }

		public DetailLocationViewModel()
		{
			certificationRepository = CertificationRepository.GetInstance();
			membershipStatusRepository = MembershipStatusRepository.GetInstance();
		}

		public string GetExamMemberId(string memberId, int certificationId, IAICertification.Models.ExamScheduleRegistration examScheduleRegistration)
		{
			return (from x in certificationRepository.GetMembers((CertificationMember x) => x.MemberId == memberId && x.CertificationId == certificationId)
					where examScheduleRegistration.Date >= x.Date && examScheduleRegistration.Date <= x.Date.AddYears(x.Certification.Duration)
					select x).LastOrDefault().ExamMemberId;
		}

		public string GetMembershipStatus(int count)
		{
			return membershipStatusRepository.Get((MembershipStatu x) => x.Count == count).FirstOrDefault().Name;
		}

		public IAICertification.Models.Member GetMember(string email)
		{
			return Members.FirstOrDefault(x => String.Equals(x.EmailIAI, email, StringComparison.OrdinalIgnoreCase));
		}

		public static string GetPhotoUrl(string photo)
		{
			if (String.IsNullOrWhiteSpace(photo)) return null;
			const string uploadsUrl = "https://membership.iaiglobal.or.id/uploads/";
			var path = photo.Trim().Replace('\\', '/');
			Uri absolute;
			if (Uri.TryCreate(path, UriKind.Absolute, out absolute) &&
				(absolute.Scheme == Uri.UriSchemeHttp || absolute.Scheme == Uri.UriSchemeHttps))
				return absolute.AbsoluteUri;

			path = path.TrimStart('~', '/');
			if (path.StartsWith("uploads/", StringComparison.OrdinalIgnoreCase))
				path = path.Substring("uploads/".Length);
			return String.IsNullOrWhiteSpace(path) ? null : uploadsUrl + path;
		}
	}
}
