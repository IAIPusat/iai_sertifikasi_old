using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.Syllabus
{
    public class EditViewModel
    {
        public List<Models.Certification> Certifications { get; set; }

        public List<Models.Course> Courses { get; set; }

        public List<Models.UnderstandingLevel> Levels { get; set; }

        public List<Models.Syllabu> SelectedSyllabuses { get; set; }
    }
}