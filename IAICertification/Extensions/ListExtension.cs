using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace IAICertification.Extensions
{
    public static class ListExtension
    {
        public static string ToExcel(this List<Object> data)
        {
            GridView gridView = new GridView();
            gridView.DataSource = data;
            gridView.DataBind();

            StringWriter stringWriter = new StringWriter();
            HtmlTextWriter htmlTextWriter = new HtmlTextWriter(stringWriter);
            gridView.RenderControl(htmlTextWriter);

            return stringWriter.ToString();
        }

    }
}