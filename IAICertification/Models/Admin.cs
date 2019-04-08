using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.Models
{
    public class Admin : User
    {
        public Admin()
        {
            Status = "";
            Application = new Application();
        }

        public string Status { get; set; }

        public Application Application { get; set; }
    }
}