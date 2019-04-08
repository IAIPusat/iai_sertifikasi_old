using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.Repositories
{
    public class NotificationRepository : BaseRepository<Notification>
    {
        private static NotificationRepository instance;

        public static NotificationRepository GetInstance()
        {
            return instance ?? (instance = new NotificationRepository());
        }
    }
}