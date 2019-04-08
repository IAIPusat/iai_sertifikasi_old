using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace IAICertification.Controllers
{
    public class ImageController : BaseController
    {
        [AuthorizeUser(Type = "Admin")]
        public User CurrUser()
        {
            return (User)Session[Key.ADMIN] ?? (User)Session[Key.USER];
        }

        [HttpPost]
        public ActionResult Save(FormCollection data)
        {
            string filePath = "";

            if (Request.Files["url"].FileName != "")
            {
                string ext = (CurrUser().Id == 0 ? CurrUser().EmailIAI : CurrUser().Id.ToString()) + "\\" + DateTime.Now.Year + "\\";
                string path = AppDomain.CurrentDomain.BaseDirectory + "..\\Files\\" + ext;
                if (!Directory.Exists(path))
                {
                    Directory.CreateDirectory(path);
                }
                string filename = Guid.NewGuid().ToString() + Path.GetExtension(Request.Files["url"].FileName);
                filePath = Path.Combine(path, filename);
                Request.Files["url"].SaveAs(filePath);

                Session["TEMP_PHOTO"] = ext.Replace("\\", "/") + filename;

                return ResponseJson("success", ext.Replace("\\", "/") + filename);
            }

            return ResponseJson("error", "");
        }
    }
}