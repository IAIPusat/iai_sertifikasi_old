using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.CaseSetting
{
    public class IndexViewModel
    {
        public List<Models.CaseSetting> CaseSettings { get; set; }

        [Required]
        public Dictionary<int, bool> Ids { get; set; }
    }
}