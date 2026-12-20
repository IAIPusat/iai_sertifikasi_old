// IAICertification, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null
// IAICertification.WebServices.PaymentWebService
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using IAICertification.Extensions;
using IAICertification.Models;
using IAICertification.WebServices;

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
	}

	public async Task<bool> AddPayment(HttpRequestBase Request, ExamScheduleRegistration registration, decimal amount, Member member, string kode)
	{
		string[] codes = kode.Split('/');
		AddParameter("EmailIAI", member.EmailIAI);
		AddParameter("NoTransaksi", codes[0] + "-" + registration.Date.Date.Month + "/" + registration.Date.Date.Year + "/" + registration.Id);
		AddParameter("TotalAmount", ((int)amount).ToString());
		AddParameter("AuditedUsername", member.Name);
		AddParameter("TanggalExpired", registration.Date.AddDays(2.0).ToString("yyyyMMddHHmmss"));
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

	public async Task<List<PaymentStatus>> GetPaymentStatus(HttpRequestBase Request, List<string> ids)
	{
		string temp = "";
		foreach (string id in ids)
		{
			temp = temp + id.ToString() + ";";
		}
		AddParameter("ListNoTransaksi", temp);
		await RequestWebServiceAsync(Request, "Pembayaran/CheckStatusDB");
		return GetPaymentStatus();
	}

	public async Task<List<PaymentStatus>> GetPaymentStatus(HttpRequestBase Request, string ids)
	{
		AddParameter("ListNoTransaksi", ids);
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
		return false;
	}

	protected bool DeletePayment()
	{
		Dictionary<string, object> temp = (Dictionary<string, object>)Deserialize(Response);
		Dictionary<string, object> tempChild = (Dictionary<string, object>)temp["Status"];
		if (int.Parse(tempChild["Code"].ToString()) == 200)
		{
			return true;
		}
		return false;
	}

	protected List<PaymentStatus> GetPaymentStatus()
	{
		Dictionary<string, object> temp = (Dictionary<string, object>)Deserialize(Response);
		Dictionary<string, object> tempChild = (Dictionary<string, object>)temp["Status"];
		if (valueHelper.IntOrDefault(tempChild["Code"]) == 200)
		{
			List<PaymentStatus> result = new List<PaymentStatus>();
			object[] list = (object[])temp["PembayaranStatus"];
			object[] array = list;
			foreach (object item in array)
			{
				tempChild = (Dictionary<string, object>)item;
				string notrans = valueHelper.StringOrDefault(tempChild["NoTransaksi"]);
				string status = ((tempChild["IDStatusPembayaran"] == null) ? "" : ((Enums.PaymentStatus)tempChild["IDStatusPembayaran"]).ToString().Replace('_', ' '));
				result.Add(new PaymentStatus
				{
					Code = notrans,
					Status = status
				});
			}
			return result;
		}
		return new List<PaymentStatus>();
	}
}
