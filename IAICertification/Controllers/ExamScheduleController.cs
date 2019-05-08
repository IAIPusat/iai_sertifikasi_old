using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Extensions;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.ExamSchedule;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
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
        private CaseTypeRepository caseTypeRepository;
        private ExamLogRepository examLogRepository;
        private ExamCorrectorRepository examCorrectorRepository;
        private ExamScheduleRegistrationRepository examScheduleRegistrationRepository;
        private LoginExamRepository loginExamRepository;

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
            caseTypeRepository = CaseTypeRepository.GetInstance();
            examLogRepository = ExamLogRepository.GetInstance();
            examCorrectorRepository = ExamCorrectorRepository.GetInstance();
            examScheduleRegistrationRepository = ExamScheduleRegistrationRepository.GetInstance();
            loginExamRepository = LoginExamRepository.GetInstance();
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
        [ValidateAntiForgeryToken]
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
        public async Task<ActionResult> Create()
        {
            CreateViewModel data = new CreateViewModel
            {
                Certifications = certificationRepository.Get(),
                Periods = periodRepository.Get(),
                Courses = courseRepository.Get(),
                Locations = await regionRepository.GetDictionary(Request),
                Correctors = userRepository.GetCorrector(),
                Invigilators = userRepository.GetInvigilator()
            };

            return View(data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Create(ExamSchedule data)
        {
            data.Users = data.Users ?? new List<User>();

            Period p = periodRepository.Find(data.PeriodId);
            if (p == null || data.ExamDate > p.EndDate || data.ExamDate < p.StartDate)
                return ResponseJson("error", "Tanggal ujian harus berada dalam periode yang dipilih");

            Course c = courseRepository.Find(data.CourseId);
            if (c == null || data.Users.Count() < c.CourseHistories.Where(x => x.ValidTo == null).LastOrDefault().CorrectorCount)
                return ResponseJson("error", "Jumlah korektor tidak mencukupi untuk subjek ujian yang dipilih");

            foreach (var item in data.ExamScheduleLocations)
            {
                foreach (var it in item.ExamScheduleLocationInvigilators)
                {
                    if (examScheduleRepository.GetInvigilators(x => x.ExamScheduleLocation.ExamSchedule.ExamDate == data.ExamDate
                        && ((x.ExamScheduleLocation.ExamSchedule.StartTime <= data.StartTime
                        && x.ExamScheduleLocation.ExamSchedule.EndTime >= data.StartTime)
                        || (x.ExamScheduleLocation.ExamSchedule.StartTime <= data.EndTime
                        && x.ExamScheduleLocation.ExamSchedule.EndTime >= data.EndTime))
                        && x.UserId == it.UserId).Count() > 0)
                        return ResponseJson("error", "Pengawas " + userRepository.Find(data.UserId).Username + " sudah ditugaskan untuk mengawas pada tanggal dan waktu yang sama");
                }
            }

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

                    it.User = userRepository.Find(it.UserId);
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
        public async Task<ActionResult> Edit()
        {
            if (Session[Key.EXAM_SCHEDULE_IDS] != null)
            {
                Dictionary<int, bool> ids = (Dictionary<int, bool>)Session[Key.EXAM_SCHEDULE_IDS];
                EditViewModel data = new EditViewModel
                {
                    Certifications = certificationRepository.Get(),
                    Periods = periodRepository.Get(),
                    Courses = courseRepository.Get(),
                    Locations = await regionRepository.GetDictionary(Request),
                    Correctors = userRepository.GetCorrector(),
                    Invigilators = userRepository.GetInvigilator(),
                    ExamSchedules = examScheduleRepository.Get(ids.Select(x => x.Key).ToList())
                };

                return View(data);
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Edit(ExamSchedule data)
        {
            data.Users = data.Users ?? new List<User>();

            Period p = periodRepository.Find(data.PeriodId);
            if (p == null || data.ExamDate > p.EndDate || data.ExamDate < p.StartDate)
                return ResponseJson("error", "Tanggal ujian harus berada dalam periode yang dipilih");

            ExamCorrector examCorrector = examCorrectorRepository.Get(x => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamScheduleId == data.Id).LastOrDefault();

            Course c = courseRepository.Find(data.CourseId);
            if (c == null || data.Users.Count() < c.CourseHistories.Where(x => (examCorrector != null && x.ValidTo != null && examCorrector.GeneratedAt < x.ValidTo) || x.ValidTo == null).OrderBy(x => x.Id).FirstOrDefault().CorrectorCount)
                return ResponseJson("error", "Jumlah korektor tidak mencukupi untuk subjek ujian yang dipilih");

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
                {
                    location = schedule.ExamScheduleLocations.Where(x => x.Location.Id == item.LocationId).FirstOrDefault();
                    location.IsIpAddressActive = item.IsIpAddressActive;
                }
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
                    foreach (var it in item.ExamScheduleLocationInvigilators.ToList())
                    {
                        item.ExamScheduleLocationInvigilators.Remove(it);
                    }
                    examScheduleRepository.RemoveLocation(item);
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
        public async Task<ActionResult> Detail(int id)
        {
            ExamSchedule examSchedule = examScheduleRepository.Find(id);

            DetailViewModel data = new DetailViewModel
            {
                ExamSchedule = examSchedule,
                Request = Request
            };

            data.Members = new List<Member>();
            foreach (var item in data.ExamSchedule.ExamScheduleLocations.ToList())
            {
                foreach (var it in item.ExamScheduleRegistrationDetails.ToList())
                {
                    data.Members.Add(await data.GetMemberIn(it.ExamScheduleRegistration.MemberId));
                }
            }

            return View(data);
        }

        [AuthorizeUser(Type = "Tutor")]
        public async Task<ActionResult> DetailLocation(int l)
        {
            ExamScheduleLocation examScheduleLocation = examScheduleRepository.GetLocations(x => x.Id == l).FirstOrDefault();

            DetailLocationViewModel data = new DetailLocationViewModel
            {
                ExamScheduleLocation = examScheduleLocation,
                Request = Request
            };

            data.Members = new List<Member>();
            foreach (var item in data.ExamScheduleLocation.ExamScheduleRegistrationDetails.ToList())
            {
                data.Members.Add(await data.GetMemberIn(item.ExamScheduleRegistration.MemberId));
            }

            return View(data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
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

                return ResponseJson("successAndRedirect", "Waktu ujian telah berhasil ditambahkan", Url.Action("DetailLocation") + "?l=" + tempId);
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
                            examScheduleRepository.RemoveLocation(item1);
                        }

                        item.Users.Clear();

                        examScheduleRepository.Delete(item);
                    }
                }
            };

            return ResponseJson("successAndRedirect", "Jadwal ujian telah dihapus", Url.Action("Index"));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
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
            CaseSetting caseSetting = caseSettingRepository.Get(x => x.CourseId == courseId && x.ValidTo == null).FirstOrDefault();

            if (caseSetting == null)
                return ResponseJson("error", "Soal belum diatur");

            int error = GenerateExamCaseNew(caseSetting, examschedules);

            if (error < 0)
                return ResponseJson("error", "Soal tidak mencukupi");
            else
                return ResponseJson("success", "Soal telah berhasil digenerate");
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult GetCorrector(int Id = -1)
        {
            List<CaseType> caseTypes = caseSettingRepository.GetCaseSettingDetails(x => x.CaseSetting.CourseId == Id && x.CaseSetting.ValidTo == null)
                .Select(x => x.CaseType)
                .Where(x => x.Name.ToLower() != "pilihan ganda")
                .ToList();

            if (caseTypes.Count() <= 0)
                return ResponseJson("success", JsonSerialize(new List<User>()));

            Course c = courseRepository.Find(Id) ?? new Course()
            {
                CertificationId = -1
            };

            List<User> users = userRepository.GetCorrector().Where(x => x.UserTypeDetails.Where(y => y.CertificationId == c.CertificationId).Count() > 0).ToList();


            foreach (var item in caseTypes)
            {
                users = users.Where(x => x.UserTypeDetails.Where(y => y.UserType.Name.ToLower() == "korektor" && y.CaseType.Id == item.Id).Count() > 0).ToList();
            }

            var data = users.Select(x => new
            {
                x.Id,
                x.Username
            }).ToList();

            return ResponseJson("success", JsonSerialize(data));
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult GetInvigilator(int Id = -1)
        {
            List<User> users = userRepository.GetInvigilator().Where(x => x.UserTypeDetails.Where(y => y.CertificationId == Id).Count() > 0).ToList();

            var data = users.Select(x => new
            {
                x.Id,
                x.Username
            }).ToList();

            return ResponseJson("success", JsonSerialize(data));
        }

        [AuthorizeUser(Type = "Admin")]
        public int GenerateExamCase(CaseSetting data, List<ExamSchedule> examschedules)
        {
            List<ExamCase> caseToAdd = new List<ExamCase>();

            ExamSchedule examSchedule = examschedules.FirstOrDefault();
            DateTime today = DateTime.Now.Date;
            DateTime todayTime = DateTime.Now;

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
                                    ExamScheduleRegistrationDetailId = j.Id,
                                    GeneratedAt = todayTime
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

            todayTime = DateTime.Now;
            foreach (var item in caseToAdd)
            {
                item.GeneratedAt = todayTime;
            }

            examCaseRepository.Add(caseToAdd);

            return 0;
        }

        [AuthorizeUser(Type = "Admin")]
        public int GenerateExamCaseNew(CaseSetting data, List<ExamSchedule> examschedules)
        {
            List<ExamCase> caseAll = new List<ExamCase>();

            DateTime today = DateTime.Now.Date;
            DateTime todayTime = DateTime.Now;

            foreach (var item in examschedules)
            {
                List<ExamCase> removed = examCaseRepository.Get(x => x.ExamScheduleRegistrationDetail.ExamScheduleLocation.ExamSchedule.Id == item.Id).ToList();
                examCaseRepository.Delete(removed);
            }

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
                    List<ExamCase> caseToAdd = new List<ExamCase>();
                    List<Case> tempCases = new List<Case>(cases);

                    int length = data.CaseSettingDetails.Count();
                    for (int ki = 0; ki < length; ki++)
                    {
                        CaseSettingDetail k = data.CaseSettingDetails.ElementAt(ki);
                        int caseNeedCount = k.CaseSettingDetailDifficulties.Sum(x => x.CaseCount);

                        for (int m = 0; m < caseNeedCount; m++)
                        {
                            List<Case> temp = tempCases
                                .Where(x => x.CaseMakerDetail.CaseMaking.CaseTypeId == k.CaseTypeId).ToList();

                            int count = temp.Select(x => x.SyllabusSubMaterial.Syllabu).Distinct().Count();
                            if (count <= 0) return -1;

                            Syllabu syllabus = temp.Select(x => x.SyllabusSubMaterial.Syllabu).Distinct().OrderBy(x => x.Id).ElementAt(m % count);

                            count = temp.Select(x => x.SyllabusSubMaterial).Where(x => x.SyllabusId == syllabus.Id).Distinct().Count();
                            if (count <= 0) return -1;

                            int syllabus_idx = rand.Next(count);
                            int subMaterialId = temp.Select(x => x.SyllabusSubMaterial).Where(x => x.SyllabusId == syllabus.Id).Distinct().ElementAt(syllabus_idx).Id;

                            List<Case> specCase = temp.Where(x => x.SyllabusSubMaterialId == subMaterialId).ToList();
                            if (specCase.Count <= 0) return -1;

                            specCase = specCase
                                    .Select(x => GetParent(x))
                                    .Distinct().ToList();

                            List<Case> tempSpecCase = specCase
                                    .Select(x => new
                                    {
                                        Case = x,
                                        Counts = BundleCount(x),
                                    })
                                    .Where(x =>
                                        x.Counts[0] <= Needs(k, 108, caseToAdd)
                                        && x.Counts[1] <= Needs(k, 109, caseToAdd)
                                        && x.Counts[2] <= Needs(k, 110, caseToAdd)
                                    )
                                    .Select(x => x.Case).ToList();

                            bool suitable = false;
                            if (tempSpecCase.Count() > 0)
                            {
                                specCase = tempSpecCase;
                                suitable = true;
                            }

                            int idx = rand.Next(specCase.Count);
                            Case c = specCase.ElementAt(idx);

                            if (suitable)
                            {
                                caseToAdd.AddRange(GetBundle(c, j.Id, todayTime));
                            }
                            else
                            {
                                List<ExamCase> tempCaseToAdd = caseToAdd
                                    .Select(x => new
                                    {
                                        ExamCase = x,
                                        Case = caseRepository.Find(x.CaseId)
                                    })
                                    .Where(x => x.Case.CaseMakerDetail.CaseMaking.CaseTypeId == k.CaseTypeId)
                                    .Where(x => GetParent(x.Case).Case1 != null && GetParent(x.Case).Case1.Count() > 0)
                                    .Select(x => x.ExamCase)
                                    .ToList();

                                tempSpecCase = specCase
                                        .Select(x => new
                                        {
                                            Case = x,
                                            Counts = BundleCount(x),
                                        })
                                        .Where(x =>
                                            x.Counts[0] <= Needs(k, 108, tempCaseToAdd)
                                            && x.Counts[1] <= Needs(k, 109, tempCaseToAdd)
                                            && x.Counts[2] <= Needs(k, 110, tempCaseToAdd)
                                        )
                                        .Select(x => x.Case).ToList();

                                suitable = false;
                                if (tempSpecCase.Count() > 0)
                                {
                                    specCase = tempSpecCase;
                                    suitable = true;
                                }

                                idx = rand.Next(specCase.Count);
                                c = specCase.ElementAt(idx);

                                if (suitable)
                                {
                                    caseToAdd.AddRange(GetBundle(c, j.Id, todayTime));

                                    int easy = Over(k, 108, caseToAdd);
                                    List<ExamCase> removeCase = caseToAdd
                                        .Select(x => new
                                        {
                                            ExamCase = x,
                                            Case = caseRepository.Find(x.CaseId)
                                        })
                                        .Where(x => x.Case.CaseMakerDetail.CaseMaking.CaseTypeId == k.CaseTypeId)
                                        .Where(x => GetParent(x.Case).Case1 == null || GetParent(x.Case).Case1.Count() <= 0)
                                        .Where(x => x.Case.CaseDifficultyId == 108)
                                        .Select(x => x.ExamCase)
                                        .Take(easy)
                                        .ToList();

                                    foreach (var item in removeCase)
                                    {
                                        caseToAdd.Remove(item);
                                        tempCases.Add(caseRepository.Find(item.CaseId));
                                    }

                                    int medium = Over(k, 109, caseToAdd);
                                    removeCase = caseToAdd
                                        .Select(x => new
                                        {
                                            ExamCase = x,
                                            Case = caseRepository.Find(x.CaseId)
                                        })
                                        .Where(x => x.Case.CaseMakerDetail.CaseMaking.CaseTypeId == k.CaseTypeId)
                                        .Where(x => GetParent(x.Case).Case1 == null || GetParent(x.Case).Case1.Count() <= 0)
                                        .Where(x => x.Case.CaseDifficultyId == 109)
                                        .Select(x => x.ExamCase)
                                        .Take(medium)
                                        .ToList();

                                    foreach (var item in removeCase)
                                    {
                                        caseToAdd.Remove(item);
                                        tempCases.Add(caseRepository.Find(item.CaseId));
                                    }

                                    int hard = Over(k, 110, caseToAdd);
                                    removeCase = caseToAdd
                                        .Select(x => new
                                        {
                                            ExamCase = x,
                                            Case = caseRepository.Find(x.CaseId)
                                        })
                                        .Where(x => x.Case.CaseMakerDetail.CaseMaking.CaseTypeId == k.CaseTypeId)
                                        .Where(x => GetParent(x.Case).Case1 == null || GetParent(x.Case).Case1.Count() <= 0)
                                        .Where(x => x.Case.CaseDifficultyId == 110)
                                        .Select(x => x.ExamCase)
                                        .Take(hard)
                                        .ToList();

                                    foreach (var item in removeCase)
                                    {
                                        caseToAdd.Remove(item);
                                        tempCases.Add(caseRepository.Find(item.CaseId));
                                    }
                                }
                                else
                                {
                                    List<ExamCase> all = GetBundle(c, j.Id, todayTime);
                                    List<ExamCase> easy = all.Where(x => x.Case.CaseDifficultyId == 108).Take(Needs(k, 108, caseToAdd)).ToList();
                                    List<ExamCase> medium = all.Where(x => x.Case.CaseDifficultyId == 109).Take(Needs(k, 109, caseToAdd)).ToList();
                                    List<ExamCase> hard = all.Where(x => x.Case.CaseDifficultyId == 110).Take(Needs(k, 110, caseToAdd)).ToList();

                                    caseToAdd.AddRange(easy);
                                    caseToAdd.AddRange(medium);
                                    caseToAdd.AddRange(hard);
                                }
                            }

                            m = caseToAdd.Where(x => caseRepository.Find(x.CaseId).CaseMakerDetail.CaseMaking.CaseTypeId == k.CaseTypeId).Count();
                            m--;

                            foreach (var item in caseToAdd)
                            {
                                Case cRemove = tempCases.Where(x => x.Id == item.CaseId).FirstOrDefault();
                                if (cRemove != null)
                                    tempCases.Remove(cRemove);
                            }
                        }
                    }
                    caseAll.AddRange(caseToAdd);
                }
            }

            todayTime = DateTime.Now;
            foreach (var item in caseAll)
            {
                item.GeneratedAt = todayTime;
            }

            examCaseRepository.Add(caseAll);

            return 0;
        }

        [AuthorizeUser(Type = "Admin")]
        private int Over(CaseSettingDetail detail, int difficultyId, List<ExamCase> caseToAdd)
        {
            CaseSettingDetailDifficulty temp = detail.CaseSettingDetailDifficulties.Where(y => y.CaseDifficultyId == difficultyId).FirstOrDefault();
            int needs = temp == null ? 0 : temp.CaseCount;
            int exists = caseToAdd
                .Select(x => caseRepository.Find(x.CaseId))
                .Where(x => x.CaseDifficultyId == difficultyId 
                && x.CaseMakerDetail.CaseMaking.CaseTypeId == detail.CaseTypeId).Count();

            return exists - needs < 0 ? 0 : exists - needs;
        }

        [AuthorizeUser(Type = "Admin")]
        private int Needs(CaseSettingDetail detail, int difficultyId, List<ExamCase> caseToAdd)
        {
            CaseSettingDetailDifficulty temp = detail.CaseSettingDetailDifficulties.Where(y => y.CaseDifficultyId == difficultyId).FirstOrDefault();
            int needs = temp == null ? 0 : temp.CaseCount;
            int exists = caseToAdd
                .Select(x => caseRepository.Find(x.CaseId))
                .Where(x => x.CaseDifficultyId == difficultyId
                && x.CaseMakerDetail.CaseMaking.CaseTypeId == detail.CaseTypeId).Count();

            return needs - exists < 0 ? 0 : needs - exists;
        }

        [AuthorizeUser(Type = "Admin")]
        private List<ExamCase> GetBundle(Case c, int regisDetailId, DateTime todayTime)
        {
            List<ExamCase> temp = new List<ExamCase>();
            temp.Add(new ExamCase
            {
                CaseId = c.Id,
                ExamScheduleRegistrationDetailId = regisDetailId,
                GeneratedAt = todayTime
            });

            foreach (var item in c.Case1)
            {
                temp.AddRange(GetBundle(item, regisDetailId, todayTime));
            }

            return temp;
        }

        [AuthorizeUser(Type = "Admin")]
        private Case GetParent(Case c)
        {
            if (c.Case2 == null)
                return c;

            return GetParent(c.Case2);
        }

        [AuthorizeUser(Type = "Admin")]
        private int[] BundleCount(Case cas)
        {
            int[] count = new int[] { 0, 0, 0 };
            count[cas.CaseDifficultyId - 108] += 1;

            foreach (var c in cas.Case1)
            {
                int[] result = BundleCount(c);
                for (int i = 0; i < 3; i++)
                {
                    count[i] += result[i];
                }
            }

            return count;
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
            int duration = caseSettingRepository.Get(x => x.CourseId == courseId && x.ValidTo == null)
                .SelectMany(x => x.CaseSettingDetails)
                .Sum(x => x.Duration);

            TimeSpan end = start.Add(new TimeSpan(0, duration, 0));

            return ResponseJson("success", end.ToTime());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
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
        [ValidateAntiForgeryToken]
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
        [ValidateAntiForgeryToken]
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
        [ValidateAntiForgeryToken]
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

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult ContinueExam(int detailId)
        {
            ExamLog log = examLogRepository.Get(x => x.ExamScheduleRegistrationDetailId == detailId && x.StatusId == 4).LastOrDefault();

            if (log != null)
            {
                examLogRepository.Delete(log);
            }

            return ResponseJson("success", "Peserta bisa melanjutkan ujian");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Tutor")]
        public ActionResult GetAbsent(int locationId)
        {
            var examLogs = examScheduleRegistrationRepository.GetRegistrationDetails(x => x.ExamScheduleLocationId == locationId).Select(x => new 
            {
                email = x.ExamScheduleRegistration.MemberId,
                status = x.ExamLogs.Count() <= 0 ? "Belum ujian" : x.ExamLogs.Where(y => y.StatusId == 3).Count() <= 0 ? "Sudah siap ujian" : "Sudah ujian"
            });

            return ResponseJson("success", JsonSerialize(examLogs));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult ResetLoginExam(string memberId)
        {
            LoginExam loginExam = loginExamRepository.Get(x => x.MemberId == memberId).LastOrDefault();

            if (loginExam != null)
                loginExamRepository.Delete(loginExam);

            return ResponseJson("success", "Peserta bisa melanjutkan ujian");
        }
    }
}