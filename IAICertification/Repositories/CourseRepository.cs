using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.Repositories
{
    public class CourseRepository : BaseRepository<Course>
    {
        private static CourseRepository instance;

        public static CourseRepository GetInstance()
        {
            return instance ?? (instance = new CourseRepository());
        }

        public void RemoveHistory(Course c)
        {
            Db().CourseHistories.RemoveRange(c.CourseHistories.ToList());
        }
    }
}