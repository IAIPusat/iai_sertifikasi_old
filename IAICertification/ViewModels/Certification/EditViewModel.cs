using System.Collections.Generic;
using IAICertification.Models;

namespace IAICertification.ViewModels.Certification
{

	public class EditViewModel
	{
		public List<IAICertification.Models.Certification> SelectedCertifications { get; set; }

		public List<IAICertification.Models.DocumentType> AllDocumentTypes { get; set; }

		public List<IAICertification.Models.MembershipType> AllMembershipTypes { get; set; }

		public IAICertification.Models.Certification Certification { get; set; }

		public List<IAICertification.Models.DocumentType> DocumentTypes { get; set; }

		public Dictionary<int, bool> IsPackets { get; set; }
	}
}