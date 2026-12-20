using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Web.Mvc;
using ClosedXML.Excel;
using IAICertification.ActionFilters;

namespace IAICertification.Controllers
{

	public class FileController : BaseController
	{
		[AuthorizeUser(Type = "Admin")]
		public DataTable TextToDataTableAdmin(string data)
		{
			return TextToDataTableAdminTutorReviewerMember(data);
		}

		[AuthorizeUser(Type = "Tutor")]
		public DataTable TextToDataTableTutor(string data)
		{
			return TextToDataTableAdminTutorReviewerMember(data);
		}

		[AuthorizeUser(Type = "Reviewer")]
		public DataTable TextToDataTableReviewer(string data)
		{
			return TextToDataTableAdminTutorReviewerMember(data);
		}

		[AuthorizeUser(Type = "Member")]
		public DataTable TextToDataTableMember(string data)
		{
			return TextToDataTableAdminTutorReviewerMember(data);
		}

		[AuthorizeUser(Type = "Admin|Tutor|Reviewer|Member")]
		public DataTable TextToDataTableAdminTutorReviewerMember(string data)
		{
			DataTable result = new DataTable();
			List<string> title = new List<string>();
			string[] rows = data.Split(new string[1] { "\"\n\"" }, StringSplitOptions.None);
			for (int i = 0; i < rows.Length; i++)
			{
				DataRow temp = result.NewRow();
				string[] columns = rows[i].Split(new string[1] { "\",\"" }, StringSplitOptions.None);
				for (int j = 0; j < columns.Length; j++)
				{
					string text = columns[j];
					if (i == 0 && j == 0)
					{
						text = text.Remove(0, 1);
					}
					else if (i == rows.Length - 1 && j == columns.Length - 1)
					{
						text = text.Remove(text.Length - 1, 1);
					}
					text = text.Trim();
					if (i == 0)
					{
						result.Columns.Add(text);
					}
					else
					{
						temp[j] = text;
					}
				}
				if (i > 0)
				{
					result.Rows.Add(temp);
				}
			}
			return result;
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin")]
		public ActionResult ExportToExcelAdmin(string data, string title)
		{
			return ExportToExcelAdmintTutorReviewerMember(data, title, "Admin");
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Tutor")]
		public ActionResult ExportToExcelTutor(string data, string title)
		{
			return ExportToExcelAdmintTutorReviewerMember(data, title, "Tutor");
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Reviewer")]
		public ActionResult ExportToExcelReviewer(string data, string title)
		{
			return ExportToExcelAdmintTutorReviewerMember(data, title, "Reviewer");
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Member")]
		public ActionResult ExportToExcelMember(string data, string title)
		{
			return ExportToExcelAdmintTutorReviewerMember(data, title, "Member");
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[AuthorizeUser(Type = "Admin|Tutor|Reviewer|Member")]
		public ActionResult ExportToExcelAdmintTutorReviewerMember(string data, string title, string type)
		{
			DataTable dataTable = new DataTable();
			XLWorkbook workbook = new XLWorkbook();
			workbook.Worksheets.Add(TextToDataTableAdminTutorReviewerMember(data), "Data");
			FileStream file = new FileStream(AppDomain.CurrentDomain.BaseDirectory + "..\\Files\\" + title + ".xlsx", FileMode.Create, FileAccess.Write);
			workbook.SaveAs(file);
			file.Flush();
			file.Close();
			return ResponseJson("success", "/File/Download" + type + "?title=" + title);
		}

		[AuthorizeUser(Type = "Admin")]
		public FileResult DownloadAdmin(string title)
		{
			return DownloadAdminTutorReviewerMember(title);
		}

		[AuthorizeUser(Type = "Tutor")]
		public FileResult DownloadTutor(string title)
		{
			return DownloadAdminTutorReviewerMember(title);
		}

		[AuthorizeUser(Type = "Reviewer")]
		public FileResult DownloadReviewer(string title)
		{
			return DownloadAdminTutorReviewerMember(title);
		}

		[AuthorizeUser(Type = "Member")]
		public FileResult DownloadMember(string title)
		{
			return DownloadAdminTutorReviewerMember(title);
		}

		[AuthorizeUser(Type = "Admin|Tutor|Reviewer|Member")]
		public FileResult DownloadAdminTutorReviewerMember(string title)
		{
			return File(AppDomain.CurrentDomain.BaseDirectory + "..\\Files\\" + title + ".xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
		}
	}
}