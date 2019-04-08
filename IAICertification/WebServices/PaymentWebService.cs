using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using static IAICertification.Extensions.Enums;

namespace IAICertification.WebServices
{
    public class PaymentWebService : BaseWebService
    {
        private static PaymentWebService instance;

        public static PaymentWebService GetInstance()
        {
            if (HttpContext.Current.Items["PaymentWebService"] == null)
            {
                HttpContext.Current.Items.Add("PaymentWebService", new PaymentWebService());
            }

            return (PaymentWebService)HttpContext.Current.Items["PaymentWebService"];
            //return instance ?? (instance = new PaymentWebService());
        }

        public async Task<bool> AddPayment(HttpRequestBase Request, ExamScheduleRegistration registration, decimal amount, Member member, string kode)
        {
            string[] codes = kode.Split('/');

            AddParameter("EmailIAI", member.EmailIAI);
            AddParameter("NoTransaksi", codes[0] + "-" + registration.Date.Date.Month + "/" + registration.Date.Date.Year + "/" + registration.Id);
            AddParameter("TotalAmount", ((int)amount).ToString());
            AddParameter("AuditedUsername", member.Name);
            AddParameter("TanggalExpired", registration.Date.AddDays(2).ToString("yyyyMMddHHmmss"));
            AddParameter("Deskripsi", "Pendaftaran Ujian Untuk Sertifikasi " + registration.ExamScheduleRegistrationDetails.FirstOrDefault().ExamScheduleLocation.ExamSchedule.Course.Certification.Name);

            await RequestWebServiceAsync(Request, "Pembayaran/Create");

            return AddPayment();
        }

        public async Task<bool> DeletePayment(HttpRequestBase Request, string kode, string name)
        {
            AddParameter("NoTransaksi", kode);
            AddParameter("AuditedUsername", name);

            await RequestWebServiceAsync(Request, "Pembayaran/Delete");

            return DeletePayment();
        }


        public Dictionary<string, string> OpenPayment(string id)
        {
            AddParameter("NoTransaksi", id.ToString());

            return GetParameters();
        }

        public async Task<List<Models.PaymentStatus>> GetPaymentStatus(HttpRequestBase Request, List<string> ids)
        {
            string temp = "";
            foreach (var id in ids)
            {
                temp += id.ToString() + ";";
            }

            AddParameter("ListNoTransaksi", temp);

            await RequestWebServiceAsync(Request, "Pembayaran/CheckStatusDB");

            return GetPaymentStatus();
        }

        protected bool AddPayment()
        {
            Dictionary<string, object> temp = (Dictionary<string, object>)Deserialize(Response);

            Dictionary<string, object> tempChild = (Dictionary<string, object>)temp["Status"];

            if (valueHelper.IntOrDefault(tempChild["Code"]) == 200)
            {
                return true;
            }
            else
            {
                return false;
            }
        }

        protected bool DeletePayment()
        {
            Dictionary<string, object> temp = (Dictionary<string, object>)Deserialize(Response);

            Dictionary<string, object> tempChild = (Dictionary<string, object>)temp["Status"];

            if (Int32.Parse(tempChild["Code"].ToString()) == 200)
            {
                return true;
            }
            else
            {
                return false;
            }
        }

        protected List<Models.PaymentStatus> GetPaymentStatus()
        {
            Dictionary<string, object> temp = (Dictionary<string, object>)Deserialize(Response);

            Dictionary<string, object> tempChild = (Dictionary<string, object>)temp["Status"];

            if (valueHelper.IntOrDefault(tempChild["Code"]) == 200)
            {
                List<Models.PaymentStatus> result = new List<Models.PaymentStatus>();

                object[] list = (object[])temp["PembayaranStatus"];

                foreach (var item in list)
                {
                    tempChild = (Dictionary<string, object>)item;

                    string notrans = valueHelper.StringOrDefault(tempChild["NoTransaksi"]);
                    string status = tempChild["IDStatusPembayaran"] == null ? "" : ((Extensions.Enums.PaymentStatus)tempChild["IDStatusPembayaran"]).ToString().Replace('_', ' ');

                    result.Add(new Models.PaymentStatus
                    {
                        Code = notrans,
                        Status = status
                    });
                }

                return result;
            }
            else
            {
                return new List<Models.PaymentStatus>();
            }
        }
    }
}