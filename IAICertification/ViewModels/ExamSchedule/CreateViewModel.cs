using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.ExamSchedule
{
    public class CreateViewModel
    {
        public List<Models.Certification> Certifications { get; set; }

        public List<Models.Period> Periods { get; set; }

        public List<Models.Cost> Costs { get; set; }

        public List<Course> Courses { get; set; }

        public Dictionary<Location, WebServiceRegion> Locations { get; set; }

        public List<Models.User> Correctors { get; set; }

        public List<Models.User> Invigilators { get; set; }
    }
}