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
    
        //public static DatabaseRepository GetInstance()
        //{
        //    if (instance == null)
        //    {
        //        lock (instanceLock)
        //        {
        //            if (instance == null)
        //            {
        //                instance = new DatabaseRepository();
        //            }
        //        }
        //    }
        //    return instance;
        //}

        public static DatabaseRepository GetInstance()
        {
            if (HttpContext.Current.Items["DatabaseRepository"] == null)
            {
                lock (instanceLock)
                {
                    if (HttpContext.Current.Items["DatabaseRepository"] == null)
                    {
                        HttpContext.Current.Items.Add("DatabaseRepository", new DatabaseRepository());
                    }
                }
            }
            return (DatabaseRepository)HttpContext.Current.Items["DatabaseRepository"];
        }

        public static void RefreshInstance()
        {
            //lock (instanceLock)
            //{
            //    instance = new DatabaseRepository();
            //}

            HttpContext.Current.Items["NeedRefresh"] = true;

            lock (instanceLock)
            {
                if ((bool)HttpContext.Current.Items["NeedRefresh"] == true)
                {
                    HttpContext.Current.Items["DatabaseRepository"] = new DatabaseRepository();
                    HttpContext.Current.Items["NeedRefresh"] = false;
                }
            }
        }
    }
}