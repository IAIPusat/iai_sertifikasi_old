using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Extensions;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.Tutor;
using IAICertification.WebServices;

namespace IAICertification.Controllers
{

	public class TutorController : UserController
	{
		private UserRepository userRepository;

		private CaseRoleRepository caseRoleRepository;

		private EmailRepository emailRepository;

		private ProvinceWebService provinceWebService;

		private CityWebService cityWebService;

		private CaseTypeRepository caseTypeRepository;

		private CertificationRepository certificationRepository;

		private UserRoleRepository userRoleRepository;

		private LoginExamRepository loginExamRepository;

		private DeviceTransferHistoryRepository deviceTransferHistoryRepository;

		public TutorController()
		{
			userRepository = UserRepository.GetInstance();
			caseRoleRepository = CaseRoleRepository.GetInstance();
			emailRepository = EmailRepository.GetInstance();
			provinceWebService = ProvinceWebService.GetInstance();
			cityWebService = CityWebService.GetInstance();
			caseTypeRepository = CaseTypeRepository.GetInstance();
			certificationRepository = CertificationRepository.GetInstance();
			userRoleRepository = UserRoleRepository.GetInstance();
			loginExamRepository = LoginExamRepository.GetInstance();
			deviceTransferHistoryRepository = DeviceTransferHistoryRepository.GetInstance();
		}

		[AuthorizeUser(Type = "Tutor")]
		public ActionResult DeviceTransfers()
		{
			return View(new DeviceTransfersViewModel
			{
				PendingRequests = new List<DeviceTransferViewModel>(),
				History = new List<DeviceTransferHistoryViewModel>()
			});
		}

		[HttpGet]
		[AuthorizeUser(Type = "Tutor")]
		public ActionResult GetPendingDeviceTransfers()
		{
			var requests = loginExamRepository.Get(x => x.Token.StartsWith("TRANSFER_PENDING|") && x.Expire > System.DateTime.Now)
				.Select(x => new
				{
					memberId = x.MemberId,
					loginExamId = x.Id,
					requestedAt = x.Expire.AddHours(-12).ToString("dd-MM-yyyy HH:mm:ss"),
					reason = x.TransferReason
				}).ToList();
			return Json(new { requests }, JsonRequestBehavior.AllowGet);
		}

		[HttpGet]
		[AuthorizeUser(Type = "Tutor")]
		public ActionResult GetDeviceTransferHistory()
		{
			var rows = deviceTransferHistoryRepository.GetRecent(100).Select(x => new
			{
				id = x.Id,
				memberId = x.MemberId,
				requestedAt = x.RequestedAt.ToString("dd-MM-yyyy HH:mm:ss"),
				reason = x.Reason,
				status = x.Status == "Approved" ? "Disetujui" : x.Status == "Rejected" ? "Ditolak" :
					x.Status == "Resolved" ? "Sudah ditangani" : x.Status == "Detected" ? "Login ganda terdeteksi" : "Menunggu",
				processedAt = x.ProcessedAt.HasValue ? x.ProcessedAt.Value.ToString("dd-MM-yyyy HH:mm:ss") : "-",
				processedBy = string.IsNullOrWhiteSpace(x.ProcessedBy) ? "-" : x.ProcessedBy
			}).ToList();
			return Json(new { data = rows }, JsonRequestBehavior.AllowGet);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Tutor")]
		public ActionResult GetDoubleLoginAlerts(long afterId = 0)
		{
			var detections = deviceTransferHistoryRepository.GetDetectionsAfter(afterId, System.DateTime.Now.AddMinutes(-1), 20);
			long latestId = detections.Count > 0 ? detections[detections.Count - 1].Id : afterId;
			var assignedDetectionIds = new HashSet<long>();
			User tutor = base.Session[Key.TUTOR] as User;

			if (tutor != null && detections.Count > 0)
			{
				List<string> memberIds = detections.Select(x => x.MemberId).Distinct().ToList();
				DateTime firstDate = detections.Min(x => x.RequestedAt).Date;
				DateTime lastDate = detections.Max(x => x.RequestedAt).Date.AddDays(1);
				var db = DatabaseRepository.GetInstance();
				var schedules = db.ExamScheduleRegistrationDetails.AsNoTracking()
					.Where(x => memberIds.Contains(x.ExamScheduleRegistration.MemberId)
						&& x.ExamScheduleLocation.ExamSchedule.ExamDate >= firstDate
						&& x.ExamScheduleLocation.ExamSchedule.ExamDate < lastDate
						&& x.ExamScheduleLocation.ExamScheduleLocationInvigilators.Any(y => y.UserId == tutor.Id))
					.Select(x => new
					{
						x.Id,
						MemberId = x.ExamScheduleRegistration.MemberId,
						ExamDate = x.ExamScheduleLocation.ExamSchedule.ExamDate,
						StartTime = x.ExamScheduleLocation.ExamSchedule.StartTime,
						EndTime = x.ExamScheduleLocation.ExamSchedule.EndTime,
						LatestApproved = x.ExamScheduleVerifications.OrderByDescending(y => y.Date)
							.Select(y => (int?)y.Approved).FirstOrDefault()
					})
					.ToList()
					.Where(x => x.LatestApproved == 1)
					.ToList();

				List<int> scheduleDetailIds = schedules.Select(x => x.Id).ToList();
				var extensions = db.TimeExtensions.AsNoTracking()
					.Where(x => scheduleDetailIds.Contains(x.ExamScheduleRegistrationDetailId))
					.OrderByDescending(x => x.Id)
					.ToList()
					.GroupBy(x => x.ExamScheduleRegistrationDetailId)
					.ToDictionary(x => x.Key, x => x.First());

				foreach (var detection in detections)
				{
					bool isAssignedTutor = schedules.Any(schedule =>
					{
						if (!string.Equals(schedule.MemberId, detection.MemberId, System.StringComparison.Ordinal) ||
							schedule.ExamDate.Date != detection.RequestedAt.Date)
							return false;

						TimeExtension extension;
						extensions.TryGetValue(schedule.Id, out extension);
						TimeSpan endTime = schedule.EndTime
							.Add(TimeSpan.FromMinutes(extension == null ? 0 : extension.ExtendTime))
							.Add(extension == null || !extension.LeftTime.HasValue ? TimeSpan.Zero : extension.LeftTime.Value);
						DateTime startAt = schedule.ExamDate.Date.Add(schedule.StartTime);
						DateTime endAt = schedule.ExamDate.Date.Add(endTime);
						return detection.RequestedAt.AddMinutes(15) >= startAt && detection.RequestedAt <= endAt;
					});

					if (isAssignedTutor)
						assignedDetectionIds.Add(detection.Id);
				}
			}

			var alerts = detections.Where(x => assignedDetectionIds.Contains(x.Id))
				.Select(x => new { x.Id, x.MemberId, RequestedAt = x.RequestedAt.ToString("dd-MM-yyyy HH:mm:ss") }).ToList();
			return ResponseJson("success", JsonSerialize(new { latestId, alerts }));
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Tutor")]
		public ActionResult DeleteDeviceTransferHistory(int historyId)
		{
			using (var transaction = DatabaseRepository.GetInstance().Database.BeginTransaction())
			{
				if (!DeleteTransferHistoryRow(historyId))
				{
					transaction.Rollback();
					return ResponseJson("error", "Riwayat tidak ditemukan atau gagal dihapus.");
				}
				transaction.Commit();
			}
			return ResponseJson("success", "Riwayat berhasil dihapus.");
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Tutor")]
		public ActionResult DeleteDeviceTransferHistoryBulk(int[] historyIds)
		{
			var ids = (historyIds ?? new int[0]).Distinct().ToList();
			if (ids.Count == 0 || ids.Count > 500)
				return ResponseJson("error", "Pilih 1 sampai 500 riwayat untuk dihapus.");

			using (var transaction = DatabaseRepository.GetInstance().Database.BeginTransaction())
			{
				foreach (int id in ids)
				{
					if (!DeleteTransferHistoryRow(id))
					{
						transaction.Rollback();
						return ResponseJson("error", "Sebagian riwayat tidak ditemukan atau gagal dihapus. Tidak ada perubahan yang disimpan.");
					}
				}
				transaction.Commit();
			}
			return ResponseJson("success", ids.Count + " riwayat berhasil dihapus.");
		}

		private bool DeleteTransferHistoryRow(int historyId)
		{
			var history = deviceTransferHistoryRepository.GetHistory(historyId);
			if (history == null) return false;

			if (history.Status == "Pending")
			{
				LoginExam request = loginExamRepository.Find(history.LoginExamId);
				if (LoginExamRepository.IsTransferPending(request))
				{
					request.Token = LoginExamRepository.GetSessionToken(request.Token);
					request.TransferReason = null;
					request.TransferSessionToken = null;
					request.Expire = System.DateTime.Now.AddHours(12);
					if (loginExamRepository.Update(request) != 0) return false;
				}
			}
			return deviceTransferHistoryRepository.DeleteHistory(historyId) == 1;
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Tutor")]
		public ActionResult DecideDeviceTransfer(int loginExamId, bool approve)
		{
			LoginExam request = loginExamRepository.Find(loginExamId);
			if (!IAICertification.Repositories.LoginExamRepository.IsTransferPending(request))
				return ResponseJson("error", "Permintaan sudah diproses atau tidak ditemukan.");
			User tutor = base.Session[Key.TUTOR] as User;
			string processedBy = tutor == null ? null : tutor.Id.ToString();
			string status = approve ? "Approved" : "Rejected";
			System.DateTime processedAt = System.DateTime.Now;
			System.DateTime requestedAt = request.Expire.AddHours(-12);
			string transferReason = request.TransferReason;
			using (var transaction = DatabaseRepository.GetInstance().Database.BeginTransaction())
			{
				int saved;
				if (approve)
				{
					string previousSessionToken = IAICertification.Repositories.LoginExamRepository.GetSessionToken(request.Token);
					request.Token = "TRANSFER_APPROVED|" + request.TransferSessionToken;
					request.TransferSessionToken = previousSessionToken;
					request.Expire = processedAt.AddHours(12);
					saved = loginExamRepository.Update(request);
				}
				else
				{
					string requestingSessionToken = request.TransferSessionToken;
					request.Token = IAICertification.Repositories.LoginExamRepository.GetSessionToken(request.Token);
					request.TransferSessionToken = requestingSessionToken;
					request.TransferReason = null;
					request.Expire = processedAt.AddHours(12);
					saved = loginExamRepository.Update(request);
				}
				if (saved != 0)
				{
					transaction.Rollback();
					return ResponseJson("error", "Keputusan gagal disimpan.");
				}
				if (deviceTransferHistoryRepository.CompleteRequest(loginExamId, request.MemberId, transferReason, status,
					requestedAt, processedAt, processedBy) < 1)
				{
					transaction.Rollback();
					return ResponseJson("error", "Riwayat keputusan gagal disimpan.");
				}
				deviceTransferHistoryRepository.RejectOtherPendingRequests(request.MemberId, loginExamId, processedAt, processedBy);
				loginExamRepository.DeleteOtherMemberLogins(request.MemberId, loginExamId);
				transaction.Commit();
			}
			string message = approve ? "Perpindahan perangkat disetujui. Minta peserta login kembali." : "Permintaan perpindahan ditolak. Peserta dapat melanjutkan dari perangkat sebelumnya.";
			return ResponseJson("successAndRedirect", message, base.Url.Action("DeviceTransfers"));
		}

		public ActionResult Tutor()
		{
			return RedirectToAction("Tutor", "Auth");
		}

		[AuthorizeUser(Type = "Admin")]
		public ActionResult Index()
		{
			IndexViewModel data = new IndexViewModel
			{
				Users = userRepository.GetTutor()
			};
			return View(data);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult Index(IndexViewModel data)
		{
			if (base.ModelState.IsValid && data.Ids.Where((KeyValuePair<int, bool> t) => t.Value).Count() > 0)
			{
				base.Session[Key.TUTOR_IDS] = data.Ids.Where((KeyValuePair<int, bool> t) => t.Value).ToDictionary((KeyValuePair<int, bool> t) => t.Key, (KeyValuePair<int, bool> t) => t.Value);
				return ResponseJson("redirect", base.Url.Action("Edit"));
			}
			return ResponseJson("redirect", base.Url.Action("Index"));
		}

		[AuthorizeUser(Type = "Admin")]
		public async Task<ActionResult> Create()
		{
			CreateViewModel createViewModel = new CreateViewModel
			{
				UserTypes = userRoleRepository.FirstOrDefault((UserRole x) => x.Name.ToLower() == "tutor").UserTypes.ToList()
			};
			CreateViewModel createViewModel2 = createViewModel;
			createViewModel2.Provinces = await provinceWebService.GetProvince(base.Request);
			createViewModel.CaseRoles = caseRoleRepository.Get();
			createViewModel.CaseTypes = caseTypeRepository.Get();
			createViewModel.Certifications = certificationRepository.GetActive();
			CreateViewModel data = createViewModel;
			base.Session["TEMP_PHOTO"] = null;
			return View(data);
		}

		[AuthorizeUser(Type = "Admin")]
		public void SendEmail(string to)
		{
			if (base.Session[Key.RESET_PASSWORD] != null)
			{
				Email email = emailRepository.Find(4).Clone();
				email.Content = email.Content.Replace("{PASSWORD}", (string)base.Session[Key.RESET_PASSWORD]);
				email.Content = HttpUtility.HtmlDecode(email.Content);
				email.Send(to);
				base.Session[Key.RESET_PASSWORD] = null;
			}
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult Create(User User)
		{
			User.UserRole = (from x in userRoleRepository.Get()
							 where x.Name.ToLower() == "tutor"
							 select x).FirstOrDefault();
			User.ProfilePhoto = ((User.ProfilePhoto == null || User.ProfilePhoto == "") ? "" : User.ProfilePhoto);
			User.Password = User.Password.ToMD5();
			userRepository.Add(User);
			base.Session["TEMP_PHOTO"] = null;
			SendEmail(User.EmailIAI);
			SendEmail(User.Email);
			return ResponseJson("successAndRedirect", "Tutor telah berhasil disimpan", base.Url.Action("Index", "Tutor"));
		}

		[AuthorizeUser(Type = "Admin")]
		public async Task<ActionResult> Edit()
		{
			if (base.Session[Key.TUTOR_IDS] != null)
			{
				int id = ((Dictionary<int, bool>)base.Session[Key.TUTOR_IDS]).FirstOrDefault().Key;
				User u = userRepository.Find(id);
				EditViewModel editViewModel = new EditViewModel
				{
					UserTypes = userRoleRepository.FirstOrDefault((UserRole x) => x.Name.ToLower() == "tutor").UserTypes.ToList(),
					User = u
				};
				EditViewModel editViewModel2 = editViewModel;
				editViewModel2.Provinces = await provinceWebService.GetProvince(base.Request);
				EditViewModel editViewModel3 = editViewModel;
				editViewModel3.Cities = await cityWebService.GetCity(base.Request, int.Parse(u.Province ?? "-1"));
				editViewModel.CaseRoles = caseRoleRepository.Get();
				editViewModel.CaseTypes = caseTypeRepository.Get();
				editViewModel.Certifications = certificationRepository.GetActive();
				EditViewModel data = editViewModel;
				base.Session["TEMP_PHOTO"] = data.User.ProfilePhoto;
				return View(data);
			}
			return RedirectToAction("Index");
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult Edit(User data)
		{
			if (data.Username == null || data.Username.Length == 0)
			{
				return RedirectToAction("Edit");
			}
			User status = userRepository.Find(data.Id);
			status.Username = data.Username;
			if (data.Password != null && data.Password != "")
			{
				status.Password = data.Password.ToMD5();
			}
			status.ProfilePhoto = ((data.ProfilePhoto == null || data.ProfilePhoto == "") ? status.ProfilePhoto : data.ProfilePhoto);
			status.HomeNumber = data.HomeNumber;
			status.EmailIAI = data.EmailIAI;
			status.Email = data.Email;
			status.Phonenumber = data.Phonenumber;
			status.BirthPlace = data.BirthPlace;
			status.BirthDate = data.BirthDate;
			status.BankAccountNumber = data.BankAccountNumber;
			status.BankName = data.BankName;
			status.IdentityCardNumber = data.IdentityCardNumber;
			status.TaxNumber = data.TaxNumber;
			status.Gender = data.Gender;
			status.Address = data.Address;
			status.Province = data.Province;
			status.City = data.City;
			status.District = data.District;
			status.Job = data.Job;
			userRepository.DeleteTypeDetails(status.UserTypeDetails.ToList());
			userRepository.DeleteEducations(status.UserEducations.ToList());
			userRepository.DeleteCertifications(status.UserCertifications.ToList());
			userRepository.DeleteJobHistories(status.UserJobHistories.ToList());
			foreach (UserTypeDetail item4 in data.UserTypeDetails)
			{
				UserTypeDetail newDetail4 = new UserTypeDetail();
				newDetail4.UserId = status.Id;
				newDetail4.UserTypeId = item4.UserTypeId;
				newDetail4.CertificationId = item4.CertificationId;
				newDetail4.CaseRoleId = item4.CaseRoleId;
				newDetail4.CaseTypeId = item4.CaseTypeId;
				newDetail4.Cost = item4.Cost;
				status.UserTypeDetails.Add(newDetail4);
			}
			foreach (UserEducation item3 in data.UserEducations)
			{
				UserEducation newDetail3 = new UserEducation();
				newDetail3.UserId = status.Id;
				newDetail3.Name = item3.Name;
				newDetail3.Institute = item3.Institute;
				newDetail3.Period = item3.Period;
				status.UserEducations.Add(newDetail3);
			}
			foreach (UserCertification item2 in data.UserCertifications)
			{
				UserCertification newDetail2 = new UserCertification();
				newDetail2.UserId = status.Id;
				newDetail2.Certification = item2.Certification;
				newDetail2.Date = item2.Date;
				newDetail2.SupportFilePath = item2.SupportFilePath;
				status.UserCertifications.Add(newDetail2);
			}
			foreach (UserJobHistory item in data.UserJobHistories)
			{
				UserJobHistory newDetail = new UserJobHistory();
				newDetail.UserId = status.Id;
				newDetail.Company = item.Company;
				newDetail.Period = item.Period;
				newDetail.Role = item.Role;
				status.UserJobHistories.Add(newDetail);
			}
			userRepository.Update(status);
			base.Session["TEMP_PHOTO"] = null;
			SendEmail(status.EmailIAI);
			SendEmail(status.Email);
			return ResponseJson("successAndRedirect", "Tutor telah berhasil diubah", base.Url.Action("Index", "Tutor"));
		}

		[AuthorizeUser(Type = "Tutor")]
		public new async Task<ActionResult> Profile()
		{
			int id = ((User)base.Session[Key.TUTOR]).Id;
			User u = userRepository.Find(id);
			EditViewModel editViewModel = new EditViewModel
			{
				UserTypes = userRoleRepository.GetTypes((UserType x) => x.UserRole.Name.ToLower() == "tutor").ToList(),
				User = u
			};
			EditViewModel editViewModel2 = editViewModel;
			editViewModel2.Provinces = await provinceWebService.GetProvince(base.Request);
			EditViewModel editViewModel3 = editViewModel;
			editViewModel3.Cities = await cityWebService.GetCity(base.Request, int.Parse(u.Province ?? "-1"));
			editViewModel.CaseRoles = caseRoleRepository.Get();
			editViewModel.CaseTypes = caseTypeRepository.Get();
			editViewModel.Certifications = certificationRepository.GetActive();
			EditViewModel data = editViewModel;
			base.Session["TEMP_PHOTO"] = data.User.ProfilePhoto;
			return View(data);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Tutor")]
		public new ActionResult Profile(User data)
		{
			int id = ((User)base.Session[Key.TUTOR]).Id;
			User status = userRepository.Find(id);
			status.Username = data.Username;
			if (data.Password != null && data.Password != "")
			{
				status.Password = data.Password.ToMD5();
			}
			status.ProfilePhoto = ((data.ProfilePhoto == null || data.ProfilePhoto == "") ? status.ProfilePhoto : data.ProfilePhoto);
			status.HomeNumber = data.HomeNumber;
			status.Email = data.Email;
			status.EmailIAI = data.EmailIAI;
			status.Phonenumber = data.Phonenumber;
			status.BirthPlace = data.BirthPlace;
			status.BirthDate = data.BirthDate;
			status.BankAccountNumber = data.BankAccountNumber;
			status.BankName = data.BankName;
			status.IdentityCardNumber = data.IdentityCardNumber;
			status.TaxNumber = data.TaxNumber;
			status.Gender = data.Gender;
			status.Address = data.Address;
			status.Province = data.Province;
			status.City = data.City;
			status.District = data.District;
			status.Job = data.Job;
			userRepository.DeleteEducations(status.UserEducations.ToList());
			userRepository.DeleteCertifications(status.UserCertifications.ToList());
			userRepository.DeleteJobHistories(status.UserJobHistories.ToList());
			foreach (UserEducation item3 in data.UserEducations)
			{
				UserEducation newDetail3 = new UserEducation();
				newDetail3.UserId = status.Id;
				newDetail3.Name = item3.Name;
				newDetail3.Institute = item3.Institute;
				newDetail3.Period = item3.Period;
				status.UserEducations.Add(newDetail3);
			}
			foreach (UserCertification item2 in data.UserCertifications)
			{
				UserCertification newDetail2 = new UserCertification();
				newDetail2.UserId = status.Id;
				newDetail2.Certification = item2.Certification;
				newDetail2.Date = item2.Date;
				newDetail2.SupportFilePath = item2.SupportFilePath;
				status.UserCertifications.Add(newDetail2);
			}
			foreach (UserJobHistory item in data.UserJobHistories)
			{
				UserJobHistory newDetail = new UserJobHistory();
				newDetail.UserId = status.Id;
				newDetail.Company = item.Company;
				newDetail.Period = item.Period;
				newDetail.Role = item.Role;
				status.UserJobHistories.Add(newDetail);
			}
			userRepository.Update(status);
			base.Session["TEMP_PHOTO"] = null;
			base.Session["Member Photo"] = "/Files/" + status.ProfilePhoto;
			SendEmail(status.EmailIAI);
			SendEmail(status.Email);
			return ResponseJson("successAndRedirect", "Profil telah berhasil diubah", base.Url.Action("Tutor", "Home"));
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult Delete(IndexViewModel data)
		{
			if (base.ModelState.IsValid && data.Ids.Where((KeyValuePair<int, bool> t) => t.Value).Count() > 0)
			{
				Dictionary<int, bool> ids = data.Ids.Where((KeyValuePair<int, bool> t) => t.Value).ToDictionary((KeyValuePair<int, bool> t) => t.Key, (KeyValuePair<int, bool> t) => t.Value);
				foreach (KeyValuePair<int, bool> item in ids)
				{
					User u = userRepository.Find(item.Key);
					userRepository.DeleteCertifications(u.UserCertifications.ToList());
					userRepository.DeleteEducations(u.UserEducations.ToList());
					userRepository.DeleteJobHistories(u.UserJobHistories.ToList());
					userRepository.DeleteTypeDetails(u.UserTypeDetails.ToList());
					userRepository.Delete(u);
				}
			}
			return ResponseJson("successAndRedirect", "Tutor berhasil dihapus", base.Url.Action("Index"));
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult GetTutorByCaseRole(int roleId, int typeId, int certificationId)
		{
			List<User> users = (from x in userRepository.GetTutor()
								where x.UserTypeDetails.Where((UserTypeDetail y) => y.UserType.Name.ToLower() == "pembuat soal" && (roleId == 0 || y.CaseRoleId == roleId) && (typeId == 0 || y.CaseTypeId == typeId) && (certificationId == 0 || y.CertificationId == certificationId)).Count() > 0
								select new User
								{
									Id = x.Id,
									Username = x.Username
								}).ToList();
			return ResponseJson("success", JsonSerialize(users));
		}
	}
}
