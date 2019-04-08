using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.Repositories
{
    public class EmailRepository : BaseRepository<Email>
    {
        private static EmailRepository instance;

        public static EmailRepository GetInstance()
        {
            return instance ?? (instance = new EmailRepository());
        }
    }
}