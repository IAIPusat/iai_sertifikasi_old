using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.Syllabus
{
    public class IndexViewModel
    {
        public List<Models.Syllabu> Syllabuses { get; set; }

        public bool WithTrash { get; set; }

        public Dictionary<int, bool> Ids { get; set; }

        public List<Models.Certification> Certifications { get; set; }

        public List<Models.Course> Courses { get; set; }
    }
}