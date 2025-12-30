using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using Marketim.Data;
using Marketim.Models;

namespace Marketim.Services
{
    public static class AuthService
    {
        public static User? CurrentUser { get; private set; }
        private static HashSet<string> _currentPerms = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public static bool Login(string username, string password, out string error)
        {
            error = "";
            username = (username ?? "").Trim();

            if (username.Length == 0 || (password ?? "").Length == 0)
            {
                error = "Kullanıcı adı ve şifre gerekli.";
                return false;
            }

            var pack = UserRepo.GetForLogin(username);
            if (pack == null)
            {
                AuditService.Write(null, "AUTH.LOGIN_FAIL", "Users", null, "{\"reason\":\"user_not_found\"}");
                error = "Kullanıcı bulunamadı.";
                return false;
            }

            var (user, passHash, passSalt) = pack.Value;

            if (!user.IsActive)
            {
                AuditService.Write(user.Id, "AUTH.LOGIN_FAIL", "Users", user.Id.ToString(), "{\"reason\":\"inactive\"}");
                error = "Kullanıcı pasif.";
                return false;
            }

            if (!Db.VerifyPassword(password, passSalt, passHash))
            {
                AuditService.Write(user.Id, "AUTH.LOGIN_FAIL", "Users", user.Id.ToString(), "{\"reason\":\"wrong_password\"}");
                error = "Şifre hatalı.";
                return false;
            }

            using var conn = Db.OpenConnection();
            _currentPerms = LoadPermissions(conn, user.RoleId);

            UserRepo.UpdateLastLogin(user.Id);

            CurrentUser = user;
            AuditService.Write(user.Id, "AUTH.LOGIN_OK", "Users", user.Id.ToString(), "{\"role\":\"" + user.RoleName + "\"}");
            return true;
        }

        public static void Logout()
        {
            if (CurrentUser != null)
                AuditService.Write(CurrentUser.Id, "AUTH.LOGOUT", "Users", CurrentUser.Id.ToString(), null);

            CurrentUser = null;
            _currentPerms = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }

        public static bool HasPermission(string key)
        {
            if (CurrentUser == null) return false;
            if (CurrentUser.RoleName.Equals("Admin", StringComparison.OrdinalIgnoreCase)) return true;
            return _currentPerms.Contains(key);
        }

        private static HashSet<string> LoadPermissions(SqliteConnection conn, long roleId)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
SELECT p.Key
FROM RolePermissions rp
JOIN Permissions p ON p.Id = rp.PermissionId
WHERE rp.RoleId = $r;";
            cmd.Parameters.AddWithValue("$r", roleId);

            using var rd = cmd.ExecuteReader();
            while (rd.Read())
                set.Add(rd.GetString(0));

            return set;
        }
    }
}
