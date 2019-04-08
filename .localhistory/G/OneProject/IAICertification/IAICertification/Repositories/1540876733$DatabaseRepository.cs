using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.Repositories
{
    public class DatabaseRepository
    {
        private static IAISertifikasiEntities db;
        
        public static IAISertifikasiEntities Get()
        {
            if (db == null)
                db = new IAISertifikasiEntities();
            return db;
        }

        public static void Refresh()
        {
            db = new IAISertifikasiEntities();
        }
    }
}