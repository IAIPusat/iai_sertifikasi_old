using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.Certification
{
	public class CreateViewModel
	{
		[Required]
		public IAICertification.Models.Certification Certification { get; set; }

		public List<IAICertification.Models.DocumentType> DocumentTypes { get; set; }

		public Dictionary<int, bool> IsPackets { get; set; }

		public List<IAICertification.Models.DocumentType> AllDocumentTypes { get; set; }

		public List<IAICertification.Models.MembershipType> AllMembershipTypes { get; set; }
	}
}