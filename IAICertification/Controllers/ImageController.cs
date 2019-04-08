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
        [AuthorizeUser(Type = "Admin|Member|Tutor|Reviewer")]
        public User CurrUser()
        {
            return (User)Session[Key.ADMIN] ?? (User)Session[Key.USER];
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeUser(Type = "Admin|Member|Tutor|Reviewer")]
        public ActionResult Save(FormCollection data)
        {
            string filePath = "";

            if (Request.Files["url"].FileName != "")
            {
                if (Request.Files["url"].ContentLength >= 4194304)
                {
                    return ResponseJson("error", "Ukuran file melebihi 4 MB");
                }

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

        [HttpPost]
        [AuthorizeUser(Type = "Admin|Member|Tutor|Reviewer")]
        public string CKEditorUpload(FormCollection data)
        {
            string filePath = "";

            if (Request.Files["upload"].FileName != "")
            {
                if (Request.Files["upload"].ContentLength >= 4194304)
                {
                    return JsonSerialize(new
                    {
                        fileName = "",
                        uploaded = "",
                        url = ""
                    });
                }

                string path = AppDomain.CurrentDomain.BaseDirectory + "..\\Files\\";
                if (!Directory.Exists(path))
                {
                    Directory.CreateDirectory(path);
                }
                string filename = Guid.NewGuid().ToString() + Path.GetExtension(Request.Files["upload"].FileName);
                filePath = Path.Combine(path, filename);
                Request.Files["upload"].SaveAs(filePath);

                // UPDATE DULU
                var obj = new
                {
                    fileName = filename,
                    uploaded = 1,
                    url =  Request.Url.ToString().Replace("/Image/CKEditorUpload", "") + "/Files/" + filename
                };

               return JsonSerialize(obj);
            }

            return JsonSerialize(new
            {
                fileName = "",
                uploaded = "",
                url = ""
            });
        }
    }
}