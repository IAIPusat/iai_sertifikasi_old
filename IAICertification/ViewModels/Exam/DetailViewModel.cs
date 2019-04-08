using IAICertification.Models;
using IAICertification.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.Exam
{
    public class DetailViewModel
    {
        public Dictionary<string, KeyValuePair<int, int>> ExamDetails { get; set; }
    }
}