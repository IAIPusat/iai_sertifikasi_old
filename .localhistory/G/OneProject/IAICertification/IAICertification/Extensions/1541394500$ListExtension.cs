using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI.WebControls;

namespace IAICertification.Extensions
{
    public static class ListExtension
    {
        public static string ToExcel(this List<Object> data)
        {
            var GridView = new GridView();
            GridView.DataSource = data;
            GridView.DataBind();



        }

    }
}