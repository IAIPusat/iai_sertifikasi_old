using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.Syllabus
{
    public class CreatePostViewModel
    {
        public Models.Syllabu Syllabus { get; set; }

        public Dictionary<int, string> SubMaterials { get; set; }
    }
}