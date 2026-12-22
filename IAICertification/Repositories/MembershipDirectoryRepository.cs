using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.Entity.Core.EntityClient;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using IAICertification.Models;

namespace IAICertification.Repositories
{
    public class MembershipDirectoryRepository
    {
        private static string ConnectionString()
        {
            var configured = ConfigurationManager.ConnectionStrings["MembershipDb"];
            if (configured != null && !String.IsNullOrWhiteSpace(configured.ConnectionString))
                return configured.ConnectionString;

            var entity = new EntityConnectionStringBuilder(
                ConfigurationManager.ConnectionStrings["IAISertifikasiEntities"].ConnectionString);
            var sql = new SqlConnectionStringBuilder(entity.ProviderConnectionString);
            sql.InitialCatalog = "iai_membership";
            return sql.ConnectionString;
        }

        public async Task<List<Member>> GetByEmailsAsync(IEnumerable<string> emails)
        {
            var keys = emails.Where(x => !String.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var members = new List<Member>();
            if (keys.Count == 0) return members;

            using (var connection = new SqlConnection(ConnectionString()))
            {
                await connection.OpenAsync();
                for (int offset = 0; offset < keys.Count; offset += 500)
                {
                    var batch = keys.Skip(offset).Take(500).ToList();
                    using (var command = connection.CreateCommand())
                    {
                        var names = new List<string>();
                        for (int i = 0; i < batch.Count; i++)
                        {
                            string parameter = "@email" + i;
                            names.Add(parameter);
                            command.Parameters.Add(parameter, SqlDbType.VarChar, 255).Value = batch[i];
                        }
                        command.CommandText = "SELECT EmailIAI, NamaLengkap, FotoProfil, NomorAnggota " +
                            "FROM dbo.trAnggota WHERE EmailIAI IN (" + String.Join(",", names) + ") ORDER BY IDAnggota DESC";
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                string email = reader.IsDBNull(0) ? "" : reader.GetString(0);
                                members.Add(new Member
                                {
                                    Id = email,
                                    EmailIAI = email,
                                    Name = reader.IsDBNull(1) ? "" : reader.GetString(1),
                                    Photo = reader.IsDBNull(2) ? "" : reader.GetString(2),
                                    MemberId = reader.IsDBNull(3) ? "" : reader.GetString(3)
                                });
                            }
                        }
                    }
                }
            }
            return members.GroupBy(x => x.EmailIAI, StringComparer.OrdinalIgnoreCase).Select(x => x.First()).ToList();
        }
    }
}
