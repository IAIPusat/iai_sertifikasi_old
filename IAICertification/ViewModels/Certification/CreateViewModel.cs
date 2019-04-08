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
        public Models.Certification Certification { get; set; }

        public List<Models.DocumentType> DocumentTypes { get; set; }

        public Dictionary<int, bool> IsPackets { get; set; }

        public List<Models.DocumentType> AllDocumentTypes { get; set; }

        public List<Models.MembershipType> AllMembershipTypes { get; set; }
    }
}