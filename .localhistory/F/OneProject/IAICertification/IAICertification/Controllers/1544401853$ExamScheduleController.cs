using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Extensions;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.ExamSchedule;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using static IAICertification.Extensions.Enums;

namespace IAICertification.Controllers
{
    public class ExamScheduleController : BaseController
    {
        private ExamScheduleRepository examScheduleRepository;
        private CertificationRepository certificationRepository;
        private PeriodRepository periodRepository;
        private CourseRepository courseRepository;
        private UserRepository userRepository;
        private CaseRepository caseRepository;
        private ExamCaseRepository examCaseRepository;
        private CaseSettingRepository caseSettingRepository;
        private NotificationRepository notificationRepository;
        private EmailRepository emailRepository;
        private RegionRepository regionRepository;
        private SyllabusRepository syllabusRepository;
        private TimeExtensionRepository timeExtensionRepository;

        public ExamScheduleController()
        {
            examScheduleRepository = ExamScheduleRepository.GetInstance();
            certificationRepository = CertificationRepository.GetInstance();
            periodRepository = PeriodRepository.GetInstance();
            courseRepository = CourseRepository.GetInstance();
            userRepository = UserRepository.GetInstance();
            caseRepository = CaseRepository.GetInstance();
            examCaseRepository = ExamCaseRepository.GetInstance();
            caseSettingRepository = CaseSettingRepository.GetInstance();
            notificationRepository = NotificationRepository.GetInstance();
            emailRepository = EmailRepository.GetInstance();
            regionRepository = RegionRepository.GetInstance();
            syllabusRepository = SyllabusRepository.GetInstance();
            timeExtensionRepository = TimeExtensionRepository.GetInstance();
        }

        [AuthorizeUser(Type = "Admin")]
        public User CurrAdmin()
        {
            return (User)Session[Key.ADMIN];
        }

        [AuthorizeUser(Type = "Tutor")]
        public User CurrUser()
        {
            return (User)Session[Key.USER];
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult Index()
        {
            IndexViewModel data = new IndexViewModel
            {
                ExamSchedules = examScheduleRepository.Get()
            };

            return View(data);
        }

        [HttpPost]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Index(IndexViewModel data)
        {
            if (ModelState.IsValid)
            {
                if (data.Ids.Where(t => t.Value).Count() > 0)
                {
                    Session[Key.EXAM_SCHEDULE_IDS] = data.Ids.Where(t => t.Value)
                                        .ToDictionary(t => t.Key, t => t.Value);
                    return ResponseJson("redirect", Url.Action("Edit"));
                }
            };

            return ResponseJson("redirect", Url.Action("Index"));
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult Create()
        {
            CreateViewModel data = new CreateViewModel
            {
                Certifications = certificationRepository.Get(),
                Periods = periodRepository.Get(),
                Courses = courseRepository.Get(),
                Locations = regionRepository.GetDictionary(Request),
                Correctors = userRepository.GetCorrector(),
                Invigilators = userRepository.GetInvigilator()
            };

            return View(data);
        }

        [HttpPost]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Create(ExamSchedule data)
        {
            data.Date = DateTime.Now;
            data.UserId = CurrAdmin().Id;

            List<User> users = new List<User>();
            foreach (var item in data.Users)
            {
                users.Add(userRepository.Find(item.Id));
            }
            data.Users = users;

            examScheduleRepository.Add(data);

            Email e = emailRepository.Find(1012).Clone();
            string content_ori = e.Content;
            string content = e.Content;

            foreach (var item in data.ExamScheduleLocations.ToList())
            {
                foreach (var it in item.ExamScheduleLocationInvigilators.ToList())
                {
                    content = content_ori;

                    Course course = courseRepository.Find(data.CourseId);
                    string location = regionRepository.GetLocations(x => x.Id == item.LocationId).FirstOrDefault().Name.ToLower();

                    content = content.Replace("{SERTIFIKASI}", course.Certification.Name.ToLower());
                    content = content.Replace("{SUBJEKUJIAN}", course.Name.ToLower());
                    content = content.Replace("{TANGGALUJIAN}", item.ExamSchedule.ExamDate.ToShortDateString());
                    content = content.Replace("{WAKTUMULAI}", item.ExamSchedule.StartTime.ToTime());
                    content = content.Replace("{WAKTUSELESAI}", item.ExamSchedule.EndTime.ToTime());
                    content = content.Replace("{LOKASI}", location);

                    Notification n = new Notification
                    {
                        From = CurrAdmin().Id.ToString(),
                        To = it.UserId.ToString(),
                        Subject = "Jadwal Mengawas Ujian",
                        SendOn = DateTime.Now,
                        Content = content,
                    };
                    notificationRepository.Add(n);

                    e.Content = content;

                    SendEmail(it.User.EmailIAI, e);
                    SendEmail(it.User.Email, e);
                }
            }

            return ResponseJson("successAndRedirect", "Jadwal ujian telah disimpan", Url.Action("Index"));
        }

        [AuthorizeUser(Type = "Admin")]
        public void SendEmail(string to, Email e)
        {
            if (to != null && to != "")
            {
                e.Send(to);
            }
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult Edit()
        {
            if (Session[Key.EXAM_SCHEDULE_IDS] != null)
            {
                Dictionary<int, bool> ids = (Dictionary<int, bool>)Session[Key.EXAM_SCHEDULE_IDS];
                EditViewModel data = new EditViewModel
                {
                    Certifications = certificationRepository.Get(),
                    Periods = periodRepository.Get(),
                    Courses = courseRepository.Get(),
                    Locations = regionRepository.GetDictionary(Request),
                    Correctors = userRepository.GetCorrector(),
                    Invigilators = userRepository.GetInvigilator(),
                    ExamSchedules = examScheduleRepository.Get(ids.Select(x => x.Key).ToList())
                };

                return View(data);
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Edit(ExamSchedule data)
        {
            ExamSchedule schedule = examScheduleRepository.Find(data.Id);
            schedule.CourseId = data.CourseId;
            schedule.ExamDate = data.ExamDate;
            schedule.EndTime = data.EndTime;
            schedule.PeriodId = data.PeriodId;
            schedule.StartTime = data.StartTime;
            schedule.UserId = CurrAdmin().Id;

            foreach (var item in data.ExamScheduleLocations.ToList())
            {
                ExamScheduleLocation location;

                if (schedule.ExamScheduleLocations.Where(x => x.LocationId == item.LocationId).Count() <= 0)
                {
                    location = item;
                    schedule.ExamScheduleLocations.Add(location);
                }
                else
                    location = schedule.ExamScheduleLocations.Where(x => x.Location.Id == item.LocationId).FirstOrDefault();

                foreach (var item1 in item.ExamScheduleLocationInvigilators.ToList())
                {
                    if (location.ExamScheduleLocationInvigilators.Where(x => x.UserId == item1.UserId).Count() <= 0)
                        location.ExamScheduleLocationInvigilators.Add(item1);
                }

                foreach (var item1 in location.ExamScheduleLocationInvigilators.ToList())
                {
                    if (item.ExamScheduleLocationInvigilators.Where(x => x.UserId == item1.UserId).Count() <= 0)
                        location.ExamScheduleLocationInvigilators.Remove(item1);
                }
            }

            foreach (var item in schedule.ExamScheduleLocations.ToList())
            {
                if (data.ExamScheduleLocations.Where(x => x.LocationId == item.LocationId).Count() <= 0)
                {
                    item.ExamScheduleLocationInvigilators.Clear();
                    schedule.ExamScheduleLocations.Remove(item);
                }
            }

            foreach (var item in data.Users.ToList())
            {
                if (schedule.Users.Where(x => x.Id == item.Id).Count() <= 0)
                    schedule.Users.Add(userRepository.Find(item.Id));
            }

            foreach (var item in schedule.Users.ToList())
            {
                if (data.Users.Where(x => x.Id == item.Id).Count() <= 0)
                    schedule.Users.Remove(item);
            }

            examScheduleRepository.Update(schedule);
            return ResponseJson("successAndRedirect", "Jadwal ujian telah diubah", Url.Action("Index"));
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult Detail(int id)
        {
            ExamSchedule examSchedule = examScheduleRepository.Find(id);

            DetailViewModel data = new DetailViewModel
            {
                ExamSchedule = examSchedule,
                Request = Request
            };

            return View(data);
        }

        [AuthorizeUser(Type = "Tutor")]
        public ActionResult DetailLocation(int l)
        {
            ExamScheduleLocation examScheduleLocation = examScheduleRepository.GetLocations(x => x.Id == l).FirstOrDefault();

            DetailLocationViewModel data = new DetailLocationViewModel
            {
                ExamScheduleLocation = examScheduleLocation,
                Request = Request
            };

            return View(data);
        }

        [HttpPost]
        [AuthorizeUser(Type = "Admin|Tutor")]
        public ActionResult Detail(int[] Id, int ExtendTime, string type = "a")
        {
            foreach (var item in Id)
            {
                List<TimeExtension> timeExtensions = timeExtensionRepository.Get(x => x.ExamScheduleRegistrationDetailId == item);

                if (timeExtensions.Count() <= 0)
                {
                    TimeExtension temp = new TimeExtension();
                    temp.ExamScheduleRegistrationDetailId = item;
                    temp.ExtendTime = ExtendTime;
                    timeExtensionRepository.Add(temp);
                }
                else
                {
                    TimeExtension temp = timeExtensions.FirstOrDefault();
                    temp.ExtendTime = ExtendTime;
                    timeExtensionRepository.Update(temp);
                }
            }
            
            int firstId = Id[0];

            if (type == "a")
            {
                int tempId = examScheduleRepository.Get(x => x.ExamScheduleLocations.SelectMany(y => y.ExamScheduleRegistrationDetails)
                                                    .Where(y => y.Id == firstId).Count() > 0).FirstOrDefault().Id;

                return ResponseJson("successAndRedirect", "Waktu ujian telah berhasil ditambahkan", Url.Action("Detail") + "?id=" + tempId);
            }
            else
            {
                int tempId = examScheduleRepository.GetLocations(x => x.ExamScheduleRegistrationDetails.Where(y => y.Id == firstId).Count() > 0).FirstOrDefault().Id;

                return ResponseJson("successAndRedirect", "Waktu ujian telah berhasil ditambahkan", Url.Action("DetailLocation") + "?id=" + tempId);
            }
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult Delete(IndexViewModel data)
        {
            if (ModelState.IsValid)
            {
                if (data.Ids.Where(t => t.Value).Count() > 0)
                {
                    Dictionary<int, bool> ids =
                        data.Ids.Where(t => t.Value)
                            .ToDictionary(t => t.Key, t => t.Value);

                    foreach (var item in examScheduleRepository.Get(ids.Select(x => x.Key).ToList()).ToList())
                    {
                        foreach (var item1 in item.ExamScheduleLocations.ToList())
                        {
                            item1.ExamScheduleLocationInvigilators.Clear();
                            item.ExamScheduleLocations.Remove(item1);
                        }

                        item.Users.Clear();

                        examScheduleRepository.Delete(item);
                    }
                }
            };

            return ResponseJson("successAndRedirect", "Jadwal ujian telah dihapus", Url.Action("Index"));
        }

        [HttpPost]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Synchronize(int id)
        {
            DateTime today = DateTime.Now.Date;

            List<ExamSchedule> examschedules = examScheduleRepository
                .Get(x => x.Id == id && x.ExamDate >= today)
                .ToList();

            if (examschedules.Count() == 0)
                return ResponseJson("error", "Jadwal ujian sudah lewat");

            ExamSchedule examSchedule = examschedules.FirstOrDefault();

            int courseId = examSchedule.CourseId;
            CaseSetting caseSetting = caseSettingRepository.Get(x => x.CourseId == courseId).FirstOrDefault();

            if (caseSetting == null)
                return ResponseJson("error", "Soal belum diatur");

            int error = GenerateExamCase(caseSetting, examschedules);

            if (error < 0)
                return ResponseJson("error", "Soal tidak mencukupi");
            else
                return ResponseJson("success", "Soal telah berhasil digenerate");
        }

        [AuthorizeUser(Type = "Admin")]
        public int GenerateExamCase(CaseSetting data, List<ExamSchedule> examschedules)
        {
            List<ExamCase> caseToAdd = new List<ExamCase>();

            ExamSchedule examSchedule = examschedules.FirstOrDefault();
            DateTime today = DateTime.Now.Date;

            List<ExamCase> removed = examCaseRepository.Get(x => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.Id == examSchedule.Id).ToList();
            examCaseRepository.Delete(removed);

            //foreach (var item in examschedules)
            //{
            //    int id = item.Id;

            //    foreach (var item3 in examCaseRepository.Get(x => x.ExamScheduleId == id).ToList())
            //    {
            //        examCaseRepository.Delete(examCaseRepository.Find(item3.Id));
            //    }
            //}


            Random rand = new Random();

            int approve = (int)CaseStatusDesc.Diterima;
            List<Case> cases = caseRepository.Get(x => x.CaseMakerDetail.CaseMaking.CourseId == data.CourseId
                                                && x.CaseReviews.Count() > 0
                                                && x.CaseMakerDetail.CaseMaking.CaseRole.Name.ToLower() == "soal ujian")
                                            .Where(x => x.CaseReviews.OrderBy(y => y.ReviewDate).LastOrDefault().Status == approve)
                                            .Where(x => x.EfectiveStartDate.HasValue && x.EfectiveStartDate.Value <= DateTime.Now.Date)
                                            .Where(x => !x.EfectiveEndDate.HasValue || (x.EfectiveEndDate.HasValue && x.EfectiveEndDate >= DateTime.Now.Date))
                                            .Where(x => !x.ExpiredDate.HasValue || (x.ExpiredDate.HasValue && x.ExpiredDate >= DateTime.Now.Date))
                                            .Where(x => x.ExamCases.Select(y => y.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule).Distinct().Count() < (x.Duration ?? 0))
                                            .ToList();

            foreach (var i in examschedules.ToList())
            {
                foreach (var j in i.ExamScheduleLocations.SelectMany(x => x.ExamScheduleRegistrationDetails).ToList())
                {
                    List<Case> tempCases = new List<Case>(cases);

                    foreach (var k in data.CaseSettingDetails.ToList())
                    {
                        foreach (var l in k.CaseSettingDetailDifficulties.ToList())
                        {
                            for (int m = 0; m < l.CaseCount; m++)
                            {
                                List<Case> temp = tempCases.Where(x => x.CaseMakerDetail.CaseMaking.CaseTypeId == k.CaseTypeId
                                                            && x.CaseDifficultyId == l.CaseDifficultyId).ToList();

                                int count = temp.Select(x => x.SyllabusSubMaterial.Syllabu).Distinct().Count();
                                if (count <= 0) return -1;

                                Syllabu syllabus = temp.Select(x => x.SyllabusSubMaterial.Syllabu).Distinct().OrderBy(x => x.Id).ElementAt(m % count);

                                count = temp.Select(x => x.SyllabusSubMaterial).Where(x => x.SyllabusId == syllabus.Id).Distinct().Count();
                                if (count <= 0) return -1;

                                int syllabus_idx = rand.Next(count);
                                int subMaterialId = temp.Select(x => x.SyllabusSubMaterial).Where(x => x.SyllabusId == syllabus.Id).Distinct().ElementAt(syllabus_idx).Id;

                                List<Case> specCase = temp.Where(x => x.SyllabusSubMaterialId == subMaterialId).ToList();

                                if (specCase.Count <= 0) return -1;

                                int idx = rand.Next(specCase.Count);
                                Case c = specCase.ElementAt(idx);
                                c = GetParent(c, caseToAdd);

                                caseToAdd.Add(new ExamCase
                                {
                                    CaseId = c.Id,
                                    ExamScheduleRegistrationDetailId = j.Id
                                });

                                tempCases.Remove(c);
                            }
                        }
                    }
                }
            }

            //List<Case> cases = new List<Case>();

            //foreach (var item in examschedules)
            //{
            //    foreach (var item1 in data.CaseSettingDetails.ToList())
            //    {
            //        foreach (var it in item1.CaseSettingDetailDifficulties.ToList())
            //        {
            //            for (int i = 0; i < it.CaseCount; i++)
            //            {
            //                int approve = (int)CaseStatusDesc.Diterima;

            //                List<Case> tempCases = caseRepository.Get(x => x.CaseMakerDetail.CaseMaking.CourseId == item.CourseId &&
            //                                                            x.CaseMakerDetail.CaseMaking.CaseTypeId == item1.CaseTypeId &&
            //                                                            x.CaseDifficultyId == it.CaseDifficultyId &&
            //                                                            x.CaseReviews.Count() > 0)
            //                                        .Where(x => x.CaseMakerDetail.CaseMaking.CaseRole.Name.ToLower() == "soal ujian")
            //                                        .Where(x => x.CaseReviews.OrderBy(y => y.ReviewDate).LastOrDefault().Status == approve)
            //                                        .Where(x => x.EfectiveStartDate.HasValue && x.EfectiveStartDate.Value <= DateTime.Now)
            //                                        .Where(x => !x.EfectiveEndDate.HasValue || (x.EfectiveEndDate.HasValue && x.EfectiveEndDate >= DateTime.Now))
            //                                        .Where(x => !x.ExpiredDate.HasValue || (x.ExpiredDate.HasValue && x.ExpiredDate >= DateTime.Now))
            //                                        .Where(x => cases.Where(y => y.Id == x.Id).Count() <= 0).ToList();

            //                if (tempCases.Count() <= 0) return -1;

            //                Case c = tempCases.ElementAt((new Random()).Next(tempCases.Count()));

            //                ExamCase examCase = new ExamCase
            //                {
            //                    ExamScheduleId = item.Id,
            //                    CaseId = c.Id
            //                };
            //                examCaseRepository.Add(examCase);

            //                cases.Add(c);
            //            }
            //        }
            //    }
            //}

            examCaseRepository.Add(caseToAdd);

            return 0;
        }

        [AuthorizeUser(Type = "Admin")]
        public Case GetParent(Case c, List<ExamCase> cases)
        {
            if (c.GroupId != null && cases.Where(x => x.CaseId == c.GroupId).Count() <= 0)
                return GetParent(c.Case2, cases);
            else
                return c;
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult GetEndTime(int courseId, TimeSpan start)
        {
            int duration = caseSettingRepository.Get(x => x.CourseId == courseId)
                .SelectMany(x => x.CaseSettingDetails)
                .Sum(x => x.Duration);

            TimeSpan end = start.Add(new TimeSpan(0, duration, 0));

            return ResponseJson("success", end.ToTime());
        }

        [HttpPost]
        [AuthorizeUser(Type = "Tutor")]
        public ActionResult GetLocations(int id)
        {
            if (id == 0)
            {
                var loc = new List<Object>();

                return ResponseJson("success", JsonSerialize(loc));
            }

            int userId = CurrUser().Id;

            var locations = examScheduleRepository.GetLocations(x => x.ExamScheduleId == id 
                && x.ExamScheduleLocationInvigilators.Where(y => y.UserId == userId).Count() > 0)
                .Select(x => new
                {
                    x.Id,
                    Location = new
                    {
                        x.Location.Name
                    }
                });
            var data = JsonSerialize(locations);

            return ResponseJson("success", data);
        }

        [HttpPost]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult GetCourses(int id)
        {
            List<Course> courses = examScheduleRepository.Get()
                .Where(x => id == 0 ? true : x.Course.CertificationId == id)
                .Select(x => x.Course)
                .Distinct()
                .ToList();

            courses = (from x in courses
                       select new Course
                       {
                           Id = x.Id,
                           Name = x.Name
                       }).ToList();

            return ResponseJson("select", JsonSerialize(courses));
        }

        [HttpPost]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult GetPeriods(int id, int courseId)
        {
            List<Period> periods = examScheduleRepository.Get()
                .Where(x => id == 0 ? true : x.Course.CertificationId == id &&
                        courseId == 0 ? true : x.CourseId == courseId)
                .Select(x => x.Period)
                .Distinct()
                .ToList();

            periods = (from x in periods
                       select new Period
                       {
                           Id = x.Id,
                           Name = x.Name
                       }).ToList();

            return ResponseJson("select", JsonSerialize(periods));
        }

        [HttpPost]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult GetExamDates(int id, int periodId, int courseId)
        {
            List<DateTime> dates = examScheduleRepository.Get()
                .Where(x => id == 0 ? true : x.Course.CertificationId == id &&
                        courseId == 0 ? true : x.CourseId == courseId &&
                        periodId == 0 ? true : x.PeriodId == periodId)
                .Where(x => x.ExamDate.AddMinutes(x.StartTime.TotalMinutes) <= DateTime.Now)
                .Select(x => x.ExamDate)
                .Distinct()
                .ToList();

            var datess = (from x in dates
                          select new
                          {
                              Id = x.ToShortDateString(),
                              Name = x.ToShortDateString()
                          }).ToList();

            return ResponseJson("select", JsonSerialize(datess));
        }
    }
}