using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.Cost
{
    public class EditPostViewModel
    {
        public List<PacketCost> PacketCosts { get; set; }

        public List<Models.Cost> Costs { get; set; }

        public int CertificationId { get; set; }
    }
}