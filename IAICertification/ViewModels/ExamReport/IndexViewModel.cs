using IAICertification.Models;
using IAICertification.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.ExamReport
{
    public class IndexViewModel
    {
        private ExamScheduleRepository examScheduleRepository;

        public IndexViewModel()
        {
            examScheduleRepository = new ExamScheduleRepository();
        }

        public List<ExamScheduleLocationInvigilator> Invigilators { get; set; }

        public ExamScheduleLocation GetExamScheduleLocation(int id)
        {
            return examScheduleRepository.GetLocations(x => x.Id == id).FirstOrDefault();
        }
    }
}