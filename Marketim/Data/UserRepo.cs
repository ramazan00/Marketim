using System;
using Microsoft.Data.Sqlite;
using Marketim.Models;

namespace Marketim.Data
{
    public static class UserRepo
    {
        public static (User? user, string passHash, string passSalt)? GetForLogin(string username)
        {
            using var conn = Db.OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
SELECT u.Id, u.Username, IFNULL(u.FullName,''), u.RoleId, IFNULL(r.Name,''), u.IsActive,
       u.PasswordHash, u.PasswordSalt
FROM Users u
JOIN Roles r ON r.Id = u.RoleId
WHERE u.Username = $u
LIMIT 1;";
            cmd.Parameters.AddWithValue("$u", username);

            using var r = cmd.ExecuteReader();
            if (!r.Read()) return null;

            var u = new User
            {
                Id = r.GetInt64(0),
                Username = r.GetString(1),
                FullName = r.GetString(2),
                RoleId = r.GetInt64(3),
                RoleName = r.GetString(4),
                IsActive = r.GetInt64(5) == 1
            };
            var hash = r.GetString(6);
            var salt = r.GetString(7);
            return (u, hash, salt);
        }

        public static void UpdateLastLogin(long userId)
        {
            using var conn = Db.OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE Users SET LastLoginAt=$t WHERE Id=$id;";
            cmd.Parameters.AddWithValue("$t", AppConfig.NowDb());
            cmd.Parameters.AddWithValue("$id", userId);
            cmd.ExecuteNonQuery();
        }
    }
}
