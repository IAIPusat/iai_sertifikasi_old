using System.Data.Entity;
using System.Data.Entity.Infrastructure;

namespace IAICertification.Models
{

	public class IAISertifikasiEntities : DbContext
	{
		public virtual DbSet<Access> Accesses { get; set; }

		public virtual DbSet<ActivityLog> ActivityLogs { get; set; }

		public virtual DbSet<Application> Applications { get; set; }

		public virtual DbSet<BackUpData> BackUpDatas { get; set; }

		public virtual DbSet<Case> Cases { get; set; }

		public virtual DbSet<CaseChoice> CaseChoices { get; set; }

		public virtual DbSet<CaseDifficulty> CaseDifficulties { get; set; }

		public virtual DbSet<CaseHistory> CaseHistories { get; set; }

		public virtual DbSet<CaseMakerDetail> CaseMakerDetails { get; set; }

		public virtual DbSet<CaseMaking> CaseMakings { get; set; }

		public virtual DbSet<CaseReview> CaseReviews { get; set; }

		public virtual DbSet<CaseReviewerDetail> CaseReviewerDetails { get; set; }

		public virtual DbSet<CaseRole> CaseRoles { get; set; }

		public virtual DbSet<CaseSetting> CaseSettings { get; set; }

		public virtual DbSet<CaseSettingDetail> CaseSettingDetails { get; set; }

		public virtual DbSet<CaseSettingDetailDifficulty> CaseSettingDetailDifficulties { get; set; }

		public virtual DbSet<CaseType> CaseTypes { get; set; }

		public virtual DbSet<Certification> Certifications { get; set; }

		public virtual DbSet<CertificationMember> CertificationMembers { get; set; }

		public virtual DbSet<CertificationMembershipType> CertificationMembershipTypes { get; set; }

		public virtual DbSet<Cost> Costs { get; set; }

		public virtual DbSet<Course> Courses { get; set; }

		public virtual DbSet<CourseHistory> CourseHistories { get; set; }

		public virtual DbSet<Document> Documents { get; set; }

		public virtual DbSet<DocumentType> DocumentTypes { get; set; }

		public virtual DbSet<DocumentVerification> DocumentVerifications { get; set; }

		public virtual DbSet<Email> Emails { get; set; }

		public virtual DbSet<ExamAnswer> ExamAnswers { get; set; }

		public virtual DbSet<ExamCase> ExamCases { get; set; }

		public virtual DbSet<ExamCorrector> ExamCorrectors { get; set; }

		public virtual DbSet<ExamLog> ExamLogs { get; set; }

		public virtual DbSet<ExamReport> ExamReports { get; set; }

		public virtual DbSet<ExamResult> ExamResults { get; set; }

		public virtual DbSet<ExamResultVerification> ExamResultVerifications { get; set; }

		public virtual DbSet<ExamResultVerificationDetail> ExamResultVerificationDetails { get; set; }

		public virtual DbSet<ExamSchedule> ExamSchedules { get; set; }

		public virtual DbSet<ExamScheduleLocation> ExamScheduleLocations { get; set; }

		public virtual DbSet<ExamScheduleLocationInvigilator> ExamScheduleLocationInvigilators { get; set; }

		public virtual DbSet<ExamScheduleRegistration> ExamScheduleRegistrations { get; set; }

		public virtual DbSet<ExamScheduleRegistrationDetail> ExamScheduleRegistrationDetails { get; set; }

		public virtual DbSet<ExamScheduleVerification> ExamScheduleVerifications { get; set; }

		public virtual DbSet<ExamScore> ExamScores { get; set; }

		public virtual DbSet<FinalScore> FinalScores { get; set; }

		public virtual DbSet<FinalScoreDetail> FinalScoreDetails { get; set; }

		public virtual DbSet<Location> Locations { get; set; }

		public virtual DbSet<LoginExam> LoginExams { get; set; }

		public virtual DbSet<MembershipStatu> MembershipStatus { get; set; }

		public virtual DbSet<MembershipType> MembershipTypes { get; set; }

		public virtual DbSet<Menu> Menus { get; set; }

		public virtual DbSet<Notification> Notifications { get; set; }

		public virtual DbSet<PacketCost> PacketCosts { get; set; }

		public virtual DbSet<PacketCostDetail> PacketCostDetails { get; set; }

		public virtual DbSet<Period> Periods { get; set; }

		public virtual DbSet<Region> Regions { get; set; }

		public virtual DbSet<Syllabu> Syllabus { get; set; }

		public virtual DbSet<SyllabusSubMaterial> SyllabusSubMaterials { get; set; }

		public virtual DbSet<TimeExtension> TimeExtensions { get; set; }

		public virtual DbSet<UnderstandingLevel> UnderstandingLevels { get; set; }

		public virtual DbSet<User> Users { get; set; }

		public virtual DbSet<UserCertification> UserCertifications { get; set; }

		public virtual DbSet<UserEducation> UserEducations { get; set; }

		public virtual DbSet<UserJobHistory> UserJobHistories { get; set; }

		public virtual DbSet<UserMenuAccess> UserMenuAccesses { get; set; }

		public virtual DbSet<UserRole> UserRoles { get; set; }

		public virtual DbSet<UserType> UserTypes { get; set; }

		public virtual DbSet<UserTypeDetail> UserTypeDetails { get; set; }

		public virtual DbSet<Yudisium> Yudisiums { get; set; }

		public IAISertifikasiEntities()
			: base("name=IAISertifikasiEntities")
		{
		}

		protected override void OnModelCreating(DbModelBuilder modelBuilder)
		{
			throw new UnintentionalCodeFirstException();
		}
	}
}