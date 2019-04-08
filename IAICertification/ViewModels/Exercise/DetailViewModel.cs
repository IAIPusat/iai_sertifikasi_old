using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.Exercise
{
    public class DetailViewModel
    {
        public List<Models.Case> Cases { get; set; }

        public Dictionary<int, string> Answers { get; set; }
    }
}