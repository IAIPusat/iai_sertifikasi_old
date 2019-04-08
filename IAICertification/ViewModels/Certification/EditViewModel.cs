using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.Certification
{
    public class EditViewModel
    {
        public List<Models.Certification> SelectedCertifications { get; set; }

        public List<Models.DocumentType> AllDocumentTypes { get; set; }

        public List<Models.MembershipType> AllMembershipTypes { get; set; }

        public Models.Certification Certification { get; set; }

        public List<Models.DocumentType> DocumentTypes { get; set; }

        public Dictionary<int, bool> IsPackets { get; set; }
    }
}