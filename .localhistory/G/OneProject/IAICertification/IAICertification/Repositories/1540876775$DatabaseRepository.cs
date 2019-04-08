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
        
        public static DatabaseRepository GetInstance()
        {
            return instance ?? (instance = new DatabaseRepository());
            
            if (indexer == null)
                db = new IAISertifikasiEntities();
            return db;
        }

        public static void Refresh()
        {
            db = new IAISertifikasiEntities();
        }
    }
}