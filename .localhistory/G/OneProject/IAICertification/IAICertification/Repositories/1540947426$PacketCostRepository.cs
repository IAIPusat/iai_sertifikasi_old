using IAICertification.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Web;

namespace IAICertification.Repositories
{
    public class PacketCostRepository : BaseRepository<PacketCost>
    {
        private static PacketCostRepository instance;

        public static PacketCostRepository GetInstance()
        {
            return instance ?? (instance = new PacketCostRepository());
        }

        public List<PacketCost> Get(List<int> ids)
        {
            return Get(x => ids.Contains(x.Id)).ToList();
        }

        public List<PacketCostDetail> GetDetail(Expression<Func<PacketCostDetail, bool>> where)
        {
            return Db().PacketCostDetails.Where(where).ToList();
        }

        public int RemoveDetail(PacketCostDetail detail)
        {
            Db().PacketCostDetails.Remove(detail);
            return SaveChanges();
        }

        public int UpdateDetail(PacketCostDetail detail)
        {
            return SaveChanges();
        }

        public int AddDetail(PacketCostDetail detail)
        {

            return SaveChanges();
        }
    }
}