using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.Repositories
{
    public class DatabaseRepository : IAISertifikasiEntities
    {
        private static IAISertifikasiEntities instance;
        
        public static IAISertifikasiEntities GetInstance()
        {
            return instance ?? (instance = new IAISertifikasiEntities());
        }

        public static void RefreshInstance()
        {
            instance = new IAISertifikasiEntities();
        }
    }
}