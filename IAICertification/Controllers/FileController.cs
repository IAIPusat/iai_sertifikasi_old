using ClosedXML.Excel;
using CrystalDecisions.CrystalReports.Engine;
using IAICertification.ActionFilters;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace IAICertification.Controllers
{
    public class FileController : BaseController
    {
        [AuthorizeUser (Type = "Admin|Tutor|Reviewer|Member")]
        public DataTable TextToDataTable(string data)
        {
            DataTable result = new DataTable();
            List<string> title = new List<string>();

            string[] rows = data.Split(new string[] { "\"\n\"" }, StringSplitOptions.None);
            for (int i = 0; i < rows.Length; i++)
            {
                DataRow temp = result.NewRow();

                string[] columns = rows[i].Split(new string[] { "\",\"" }, StringSplitOptions.None);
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
                        result.Columns.Add(text);
                    else
                        temp[j] = text;
                }

                if (i > 0)
                    result.Rows.Add(temp);
            }

            return result;
        }

        // GET: File
        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin|Tutor|Reviewer|Member")]
        public ActionResult ExportToExcel(string data, string title)
        {
            DataTable dataTable = new DataTable();

            XLWorkbook workbook = new XLWorkbook();
            workbook.Worksheets.Add(TextToDataTable(data), "Data");
            
            //Response.Clear();
            //Response.Buffer = true;
            //Response.AddHeader("content-disposition", "attachment; filename=DemoExcel.xlsx");
            //Response.ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
            //Response.Charset = "";
            
            //ms.WriteTo(Response.OutputStream);
            //Response.Flush();
            //Response.End();

            FileStream file = new FileStream(AppDomain.CurrentDomain.BaseDirectory + "..\\Files\\" + title + ".xlsx", FileMode.Create, FileAccess.Write);
            workbook.SaveAs(file);
            file.Flush();
            file.Close();

            return ResponseJson("success", "/File/Download?title=" + title);
        }

        [AuthorizeUser(Type = "Admin|Tutor|Reviewer|Member")]
        public FileResult Download(string title)
        {
            return File(AppDomain.CurrentDomain.BaseDirectory + "..\\Files\\" + title + ".xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        }

        //[AuthorizeUser(Type = "Admin|Tutor|Reviewer|Member")]
        //public FileResult DownloadCertificate(int cId)
        //{
        //    string reportName = "CrystalReport1.rpt";

        //    ReportDocument reportDocument = new ReportDocument();
        //    reportDocument.Load(Path.Combine(Server.MapPath("~/Certificates"), reportName));

        //    //reportDocument.SetDataSource();

        //    Response.Buffer = false;
        //    Response.ClearContent();
        //    Response.ClearHeaders();

        //    Stream stream = reportDocument.ExportToStream(CrystalDecisions.Shared.ExportFormatType.PortableDocFormat);
        //    stream.Seek(0, SeekOrigin.Begin);
            
        //    return File(stream, "application/pdf", reportName.Replace(".rpt", ""));
        //}
    }
}