using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.Extensions
{
    public class Enums
    {
        public enum ExamLogStatusDesc
        {
            Introduction = 1,
            Agreed = 2,
            EnterExam = 3,
            EndExam = 4
        };

        public enum PaymentStatus
        {
            Sudah_Terbayar = 1,
            Pembayaran_Gagal = 2,
            Expired = 3,
            Belum_Terbayar = 4,
            Dummy = 5
        };

        public enum TrackingStatus
        {
            Selesai = 1,
            Belum_Selesai = 2,
            Dummy = 3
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
            Belum_Lulus = 2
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