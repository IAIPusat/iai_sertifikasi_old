namespace IAICertification.Extensions
{

	public class Enums
	{
		public enum ExamLogStatusDesc
		{
			Introduction = 1,
			Agreed,
			EnterExam,
			EndExam
		}

		public enum PaymentStatus
		{
			Sudah_Terbayar = 1,
			Pembayaran_Gagal,
			Expired,
			Belum_Terbayar,
			Dummy
		}

		public enum TrackingStatus
		{
			Selesai = 1,
			Belum_Selesai,
			Dummy
		}

		public enum ApprovalStatus
		{
			Diterima = 1,
			Ditolak = -1,
			Belum_Diverifikasi = 3
		}

		public enum GraduationStatus
		{
			Lulus = 1,
			Belum_Lulus
		}

		public enum ExceptionType
		{
			SqlException = 1,
			Other = -1
		}

		public enum CaseStatusDesc
		{
			Diterima = 1,
			Revisi = 0,
			Ditolak = -1
		}
	}
}