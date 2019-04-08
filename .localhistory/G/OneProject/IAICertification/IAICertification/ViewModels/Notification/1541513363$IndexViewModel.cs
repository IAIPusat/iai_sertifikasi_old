using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.WebServices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.Notification
{
    public class IndexViewModel
    {
        private UserRepository userRepository;
        private MemberWebService memberWebService;

        public IndexViewModel()
        {
            userRepository = UserRepository.GetInstance();
            memberWebService = MemberWebService.GetInstance();
        }

        public List<Models.Notification> Notifications { get; set; }

        public HttpRequestBase Request { get; set; }

        public string GetName(string id)
        {

            if (Int32.TryParse(id, out int userId))
            {
                User user = userRepository.Find(userId);
                if (user != null)
                    return user.Username;
            }

            Models.Member member = memberWebService.GetMember(Request, id);
            return member.Id == null ? "" : member.Name;

        }

        public string GetContext(string subject)
        {
            if (subject == "Pembuatan Soal")
                return "Pembuat soal";
            else if (subject == "Review Soal")
                return "Reviewer";
            else if (subject.StartsWith("Jadwal") || subject == "Hasil Ujian" || subject == "Status Penerimaan Dokumen" || subject == "Status Penerimaan Ujian")
                return "Admin sertifikasi";
            else
                return "";
        }
    }
}