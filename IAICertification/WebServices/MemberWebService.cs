using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using IAICertification.Models;

namespace IAICertification.WebServices
{

	public class MemberWebService : BaseWebService
	{
		private static MemberWebService instance;

		public static MemberWebService GetInstance()
		{
			if (HttpContext.Current.Items["MemberWebService"] == null)
			{
				HttpContext.Current.Items.Add("MemberWebService", new MemberWebService());
			}
			return (MemberWebService)HttpContext.Current.Items["MemberWebService"];
		}

		public async Task<Member> GetMember(HttpRequestBase Request, string email)
		{
			AddParameter("EmailIAI", email);
			await RequestWebServiceAsync(Request, "Anggota/Detail");
			return GetMember();
		}

		public async Task<Member> GetMemberById(HttpRequestBase Request, string id)
		{
			AddParameter("Page", "1");
			AddParameter("NomorAnggota", id);
			await RequestWebServiceAsync(Request, "Anggota/List");
			Member member = GetMemberById();
			return await GetMember(Request, member.EmailIAI);
		}

		public async Task<Member> GetMemberByIdWithoutDetail(HttpRequestBase Request, string id)
		{
			AddParameter("Page", "1");
			AddParameter("NomorAnggota", id);
			await RequestWebServiceAsync(Request, "Anggota/List");
			return GetMemberById();
		}

		protected Member GetMember()
		{
			Dictionary<string, object> temp = (Dictionary<string, object>)Deserialize(Response);
			Dictionary<string, object> tempChild = (Dictionary<string, object>)temp["Status"];
			if (valueHelper.IntOrDefault(tempChild["Code"]) == 200)
			{
				tempChild = (Dictionary<string, object>)temp["Anggota"];
				string tglLahir = valueHelper.StringOrDefault(tempChild["TanggalLahir"]);
				Member member = new Member
				{
					Id = valueHelper.StringOrDefault(tempChild["EmailIAI"]),
					MemberId = valueHelper.StringOrDefault(tempChild["NomorAnggota"]),
					Name = valueHelper.StringOrDefault(tempChild["NamaLengkap"]),
					Photo = valueHelper.StringOrDefault(tempChild["FotoProfil"]),
					MembershipType = valueHelper.StringOrDefault(tempChild["NamaJenisAnggota"]),
					ExpiredDate = valueHelper.StringOrDefault(tempChild["TanggalBerakhir"]),
					EmailIAI = valueHelper.StringOrDefault(tempChild["EmailIAI"]),
					IDCardNumber = valueHelper.StringOrDefault(tempChild["NoKTP"]),
					TaxNumber = valueHelper.StringOrDefault(tempChild["NoNPWP"]),
					BirthPlace = valueHelper.StringOrDefault(tempChild["TempatLahir"]),
					BirthDate = ((tglLahir == "") ? DateTime.Now : new DateTime(int.Parse(tglLahir.Substring(0, 4)), int.Parse(tglLahir.Substring(4, 2)), int.Parse(tglLahir.Substring(6, 2)))),
					Address = valueHelper.StringOrDefault(tempChild["AlamatRumah"]),
					Gender = valueHelper.StringOrDefault(tempChild["JenisKelamin"]),
					Province = valueHelper.StringOrDefault(tempChild["IDProvinsi"]),
					City = valueHelper.StringOrDefault(tempChild["IDKotaKabupaten"]),
					Phonenumber = valueHelper.StringOrDefault(tempChild["HP"]),
					Email = valueHelper.StringOrDefault(tempChild["Email"])
				};
				member.BirthDateString = member.BirthDate.ToString("dd MMMM yyyy");
				return member;
			}
			return new Member();
		}

		protected Member GetMemberById()
		{
			Dictionary<string, object> temp = (Dictionary<string, object>)Deserialize(Response);
			Dictionary<string, object> tempChild = (Dictionary<string, object>)temp["Status"];
			if (valueHelper.IntOrDefault(tempChild["Code"]) == 200)
			{
				List<Member> members = new List<Member>();
				object[] list = (object[])temp["Anggota"];
				object[] array = list;
				foreach (object item in array)
				{
					tempChild = (Dictionary<string, object>)item;
					string tglLahir = valueHelper.StringOrDefault(tempChild["TanggalLahir"]);
					Member member2 = new Member();
					member2.Id = valueHelper.StringOrDefault(tempChild["EmailIAI"]);
					member2.MemberId = valueHelper.StringOrDefault(tempChild["NomorAnggota"]);
					member2.Name = valueHelper.StringOrDefault(tempChild["NamaLengkap"]);
					member2.Photo = valueHelper.StringOrDefault(tempChild["FotoProfil"]);
					member2.MembershipType = valueHelper.StringOrDefault(tempChild["NamaJenisAnggota"]);
					member2.EmailIAI = valueHelper.StringOrDefault(tempChild["EmailIAI"]);
					member2.BirthDate = ((tglLahir == "") ? DateTime.Now : DateTime.Parse(tglLahir.Substring(0, 4) + "-" + tglLahir.Substring(4, 2) + "-" + tglLahir.Substring(6, 2)));
					member2.BirthPlace = valueHelper.StringOrDefault(tempChild["Tempatlahir"]);
					Member member = member2;
					members.Add(member);
				}
				return members.FirstOrDefault();
			}
			return new Member();
		}
	}
}