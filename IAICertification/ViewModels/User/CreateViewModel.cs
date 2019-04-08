using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.ViewModels.User
{
    public class CreateViewModel
    {
        public List<Menu> Menus { get; set; }

        public List<Access> Accesses { get; set; }
    }
}