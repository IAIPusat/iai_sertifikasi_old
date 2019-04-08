using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.Repositories
{
    public class DatabaseRepository : IAISertifikasiEntities
    {
        private static DatabaseRepository instance;
        private static readonly object instanceLock = new object();

        public static DatabaseRepository GetInstance()
        {
            if (instance == null)
            {
                lock (instanceLock)
                {
                    if (instance == null)
                    {
                        instance = new DatabaseRepository();
                    }
                }
            }
            return instance ?? (instance = new DatabaseRepository());
        }

        public static void RefreshInstance()
        {
            instance = new DatabaseRepository();
        }
    }
}