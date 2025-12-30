using System.Data;
using Microsoft.Data.Sqlite;

namespace Marketim.Data
{
    public static class AuditRepo
    {
        public static void Insert(long? userId, string action, string? entity = null, string? entityId = null, string? detailJson = null)
        {
            Db.InsertAudit(userId, action, entity, entityId, detailJson);
        }

        public static DataTable GetLast(int take = 200)
        {
            using var conn = Db.OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
SELECT CreatedAt, UserId, Action, Entity, EntityId, DetailJson
FROM AuditLogs
ORDER BY Id DESC
LIMIT $t;";
            cmd.Parameters.AddWithValue("$t", take);

            using var rd = cmd.ExecuteReader();
            var dt = new DataTable();
            dt.Load(rd);
            return dt;
        }
    }
}
