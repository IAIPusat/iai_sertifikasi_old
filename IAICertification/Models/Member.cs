using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.Models
{
    public class Member : User
    {
        public string Name { get; set; }

        public string Photo { get; set; }

        public string MembershipType { get; set; }

        public string ExpiredDate { get; set; }

        public string IDCardNumber { get; set; }

        public string BirthDateString { get; set; }

        public string MemberId { get; set; }

        public new string Id { get; set; }
    }
}