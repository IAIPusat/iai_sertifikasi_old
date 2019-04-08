using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.CaseMaking
{
    public class IndexViewModel
    {
        public List<Models.CaseMaking> CaseMakings { get; set; }

        [Required]
        public Dictionary<int, bool> Ids { get; set; }
    }
}