using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.Sqlite;

namespace Marketim
{
    public static class Db
    {
        private static readonly string AppFolder =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Marketim");

        private static readonly string DbFile = Path.Combine(AppFolder, "marketim.db");

        private static readonly string ConnectionString =
            new SqliteConnectionStringBuilder
            {
                DataSource = DbFile,
                Mode = SqliteOpenMode.ReadWriteCreate,
                Cache = SqliteCacheMode.Shared
            }.ToString();

        public const string DefaultAdminUsername = "admin";
        public const string DefaultAdminPassword = "admin1234";

        public static class Perm
        {
            public const string SaleMake = "Sale.Make";
            public const string SaleVoid = "Sale.Void";
            public const string SaleRefund = "Sale.Refund";
            public const string ProductView = "Product.View";
            public const string ProductEdit = "Product.Edit";
            public const string StockEdit = "Stock.Edit";
            public const string ReportsView = "Reports.View";
            public const string SettingsEdit = "Settings.Edit";
            public const string UsersManage = "Users.Manage";
            public const string BackupManual = "Backup.Manual";
        }

        private static bool _initialized = false;
        private static readonly object _initLock = new object();

        public static void EnsureInitialized()
        {
            if (_initialized) return;

            lock (_initLock)
            {
                if (_initialized) return;

                Directory.CreateDirectory(AppFolder);

                using var conn = new SqliteConnection(ConnectionString);
                conn.Open();

                // PRAGMA'lar transaction DIŞINDA
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "PRAGMA foreign_keys = ON; PRAGMA journal_mode = WAL; PRAGMA synchronous = NORMAL;";
                    cmd.ExecuteNonQuery();
                }

                using var tx = conn.BeginTransaction();

                CreateSchema(conn, tx);
                SeedBaseData(conn, tx);

                tx.Commit();

                _initialized = true;
            }
        }

        public static SqliteConnection OpenConnection()
        {
            EnsureInitialized();
            var conn = new SqliteConnection(ConnectionString);
            conn.Open();

            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "PRAGMA foreign_keys = ON; PRAGMA journal_mode = WAL; PRAGMA synchronous = NORMAL;";
                cmd.ExecuteNonQuery();
            }

            return conn;
        }

        public static string GetSetting(string key, string defaultValue = "")
        {
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Value FROM Settings WHERE Key=$k LIMIT 1;";
            cmd.Parameters.AddWithValue("$k", key);
            var obj = cmd.ExecuteScalar();
            if (obj == null || obj == DBNull.Value) return defaultValue;
            return Convert.ToString(obj) ?? defaultValue;
        }

        public static void SetSetting(string key, string value)
        {
            using var conn = OpenConnection();
            using var tx = conn.BeginTransaction();

            using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = @"
INSERT INTO Settings(Key, Value) VALUES ($k, $v)
ON CONFLICT(Key) DO UPDATE SET Value=excluded.Value;";
            cmd.Parameters.AddWithValue("$k", key);
            cmd.Parameters.AddWithValue("$v", value ?? "");
            cmd.ExecuteNonQuery();

            tx.Commit();
        }

        public static void BackupTo(string targetFolder)
        {
            EnsureInitialized();
            Directory.CreateDirectory(targetFolder);
            var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            var target = Path.Combine(targetFolder, $"marketim_backup_{stamp}.db");
            File.Copy(DbFile, target, overwrite: true);
        }

        // ---------------- SCHEMA ----------------

        private static void CreateSchema(SqliteConnection conn, SqliteTransaction tx)
        {
            Exec(conn, tx, @"
CREATE TABLE IF NOT EXISTS Settings (
    Key TEXT PRIMARY KEY,
    Value TEXT NOT NULL
);");

            Exec(conn, tx, @"
CREATE TABLE IF NOT EXISTS Roles (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL UNIQUE
);");

            Exec(conn, tx, @"
CREATE TABLE IF NOT EXISTS Permissions (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Key TEXT NOT NULL UNIQUE,
    Title TEXT NOT NULL
);");

            Exec(conn, tx, @"
CREATE TABLE IF NOT EXISTS RolePermissions (
    RoleId INTEGER NOT NULL,
    PermissionId INTEGER NOT NULL,
    PRIMARY KEY (RoleId, PermissionId),
    FOREIGN KEY (RoleId) REFERENCES Roles(Id) ON DELETE CASCADE,
    FOREIGN KEY (PermissionId) REFERENCES Permissions(Id) ON DELETE CASCADE
);");

            Exec(conn, tx, @"
CREATE TABLE IF NOT EXISTS Users (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Username TEXT NOT NULL UNIQUE,
    PasswordHash TEXT NOT NULL,
    PasswordSalt TEXT NOT NULL,
    RoleId INTEGER NOT NULL,
    FullName TEXT,
    IsActive INTEGER NOT NULL DEFAULT 1,
    CreatedAt TEXT NOT NULL,
    LastLoginAt TEXT,
    FOREIGN KEY (RoleId) REFERENCES Roles(Id)
);");

            Exec(conn, tx, @"
CREATE TABLE IF NOT EXISTS AuditLogs (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL,
    UserId INTEGER,
    Action TEXT NOT NULL,
    Entity TEXT,
    EntityId TEXT,
    DetailJson TEXT,
    FOREIGN KEY (UserId) REFERENCES Users(Id)
);");
            Exec(conn, tx, "CREATE INDEX IF NOT EXISTS IX_AuditLogs_CreatedAt ON AuditLogs(CreatedAt);");
            Exec(conn, tx, "CREATE INDEX IF NOT EXISTS IX_AuditLogs_UserId ON AuditLogs(UserId);");

            Exec(conn, tx, @"
CREATE TABLE IF NOT EXISTS Products (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Barcode TEXT UNIQUE,
    Name TEXT NOT NULL,
    BuyPrice REAL NOT NULL DEFAULT 0,
    SellPrice REAL NOT NULL DEFAULT 0,
    VatRate INTEGER NOT NULL DEFAULT 20,
    UnitType TEXT NOT NULL DEFAULT 'Adet', -- Adet / Kilo
    StockQty REAL NOT NULL DEFAULT 0,
    MinStockQty REAL NOT NULL DEFAULT 0,
    IsWeighed INTEGER NOT NULL DEFAULT 0,
    IsActive INTEGER NOT NULL DEFAULT 1,
    CreatedAt TEXT NOT NULL,
    UpdatedAt TEXT
);");
            Exec(conn, tx, "CREATE INDEX IF NOT EXISTS IX_Products_Barcode ON Products(Barcode);");
            Exec(conn, tx, "CREATE INDEX IF NOT EXISTS IX_Products_Name ON Products(Name);");

            Exec(conn, tx, @"
CREATE TABLE IF NOT EXISTS Sales (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    SaleNo TEXT NOT NULL UNIQUE,
    CreatedAt TEXT NOT NULL,
    CashierUserId INTEGER NOT NULL,
    SubTotal REAL NOT NULL DEFAULT 0,
    VatTotal REAL NOT NULL DEFAULT 0,
    DiscountTotal REAL NOT NULL DEFAULT 0,
    GrandTotal REAL NOT NULL DEFAULT 0,
    PaymentType TEXT NOT NULL, -- Cash/Card/Meal/Credit/Mixed
    Status TEXT NOT NULL DEFAULT 'Completed', -- Completed/Cancelled/Refund
    Note TEXT,
    FOREIGN KEY (CashierUserId) REFERENCES Users(Id)
);");
            Exec(conn, tx, "CREATE INDEX IF NOT EXISTS IX_Sales_CreatedAt ON Sales(CreatedAt);");
            Exec(conn, tx, "CREATE INDEX IF NOT EXISTS IX_Sales_CashierUserId ON Sales(CashierUserId);");

            Exec(conn, tx, @"
CREATE TABLE IF NOT EXISTS SaleItems (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    SaleId INTEGER NOT NULL,
    ProductId INTEGER,
    BarcodeSnapshot TEXT,
    NameSnapshot TEXT NOT NULL,
    Qty REAL NOT NULL,
    UnitPrice REAL NOT NULL,
    LineSubTotal REAL NOT NULL,
    VatRate INTEGER NOT NULL,
    VatAmount REAL NOT NULL,
    DiscountType TEXT NOT NULL DEFAULT 'None', -- None/Percent/Amount
    DiscountValue REAL NOT NULL DEFAULT 0,
    DiscountAmount REAL NOT NULL DEFAULT 0,
    LineTotal REAL NOT NULL,
    FOREIGN KEY (SaleId) REFERENCES Sales(Id) ON DELETE CASCADE,
    FOREIGN KEY (ProductId) REFERENCES Products(Id)
);");
            Exec(conn, tx, "CREATE INDEX IF NOT EXISTS IX_SaleItems_SaleId ON SaleItems(SaleId);");
        }

        private static void SeedBaseData(SqliteConnection conn, SqliteTransaction tx)
        {
            UpsertSetting(conn, tx, "CompanyName", "Marketim");
            UpsertSetting(conn, tx, "CompanyAddress", "");
            UpsertSetting(conn, tx, "CompanyPhone", "");
            UpsertSetting(conn, tx, "ReceiptFooter", "İyi günler dileriz.");
            UpsertSetting(conn, tx, "PrinterName", "");
            UpsertSetting(conn, tx, "AutoBackupEnabled", "1");
            UpsertSetting(conn, tx, "AutoBackupFolder", Path.Combine(AppFolder, "Backups"));
            UpsertSetting(conn, tx, "ReceiptWidth", "48");      // 80mm için 48, 58mm için 32 yapabilirsin
            UpsertSetting(conn, tx, "CashDrawerEnabled", "1"); // 0 yaparsan çekmece açmaz
            UpsertSetting(conn, tx, "CutPaperEnabled", "1");   // 0 yaparsan kesmez

            var adminRoleId = EnsureRole(conn, tx, "Admin");
            var cashierRoleId = EnsureRole(conn, tx, "Kasiyer");

            var permIds = new Dictionary<string, long>
            {
                [Perm.SaleMake] = EnsurePermission(conn, tx, Perm.SaleMake, "Satış yapma"),
                [Perm.SaleVoid] = EnsurePermission(conn, tx, Perm.SaleVoid, "Satış iptal"),
                [Perm.SaleRefund] = EnsurePermission(conn, tx, Perm.SaleRefund, "İade"),
                [Perm.ProductView] = EnsurePermission(conn, tx, Perm.ProductView, "Ürün görüntüleme"),
                [Perm.ProductEdit] = EnsurePermission(conn, tx, Perm.ProductEdit, "Ürün düzenleme"),
                [Perm.StockEdit] = EnsurePermission(conn, tx, Perm.StockEdit, "Stok düzenleme"),
                [Perm.ReportsView] = EnsurePermission(conn, tx, Perm.ReportsView, "Raporları görme"),
                [Perm.SettingsEdit] = EnsurePermission(conn, tx, Perm.SettingsEdit, "Ayarları değiştirme"),
                [Perm.UsersManage] = EnsurePermission(conn, tx, Perm.UsersManage, "Kullanıcı yönetimi"),
                [Perm.BackupManual] = EnsurePermission(conn, tx, Perm.BackupManual, "Manuel yedek alma"),
            };

            foreach (var kv in permIds)
                EnsureRolePermission(conn, tx, adminRoleId, kv.Value);

            EnsureRolePermission(conn, tx, cashierRoleId, permIds[Perm.SaleMake]);
            EnsureRolePermission(conn, tx, cashierRoleId, permIds[Perm.ProductView]);

            EnsureAdminUser(conn, tx, adminRoleId);

            InsertAudit(conn, tx, null, "DB.SEED", "Db", null, "{\"status\":\"ok\"}");
        }

        private static void UpsertSetting(SqliteConnection conn, SqliteTransaction tx, string key, string value)
        {
            Exec(conn, tx, @"
INSERT INTO Settings(Key, Value) VALUES ($k, $v)
ON CONFLICT(Key) DO UPDATE SET Value=excluded.Value;",
                ("$k", key), ("$v", value));
        }

        private static long EnsureRole(SqliteConnection conn, SqliteTransaction tx, string roleName)
        {
            var id = ScalarLong(conn, tx, "SELECT Id FROM Roles WHERE Name=$n;", ("$n", roleName));
            if (id > 0) return id;

            Exec(conn, tx, "INSERT INTO Roles(Name) VALUES ($n);", ("$n", roleName));
            return ScalarLong(conn, tx, "SELECT Id FROM Roles WHERE Name=$n;", ("$n", roleName));
        }

        private static long EnsurePermission(SqliteConnection conn, SqliteTransaction tx, string key, string title)
        {
            var id = ScalarLong(conn, tx, "SELECT Id FROM Permissions WHERE Key=$k;", ("$k", key));
            if (id > 0) return id;

            Exec(conn, tx, "INSERT INTO Permissions(Key, Title) VALUES ($k, $t);", ("$k", key), ("$t", title));
            return ScalarLong(conn, tx, "SELECT Id FROM Permissions WHERE Key=$k;", ("$k", key));
        }

        private static void EnsureRolePermission(SqliteConnection conn, SqliteTransaction tx, long roleId, long permId)
        {
            Exec(conn, tx, "INSERT OR IGNORE INTO RolePermissions(RoleId, PermissionId) VALUES ($r, $p);",
                ("$r", roleId), ("$p", permId));
        }

        private static void EnsureAdminUser(SqliteConnection conn, SqliteTransaction tx, long adminRoleId)
        {
            var exists = ScalarLong(conn, tx, "SELECT Id FROM Users WHERE Username=$u;", ("$u", DefaultAdminUsername));
            if (exists > 0) return;

            var salt = GenerateSaltBase64(16);
            var hash = HashPasswordPbkdf2Base64(DefaultAdminPassword, salt);

            Exec(conn, tx, @"
INSERT INTO Users(Username, PasswordHash, PasswordSalt, RoleId, FullName, IsActive, CreatedAt)
VALUES ($u, $h, $s, $r, $f, 1, $c);",
                ("$u", DefaultAdminUsername),
                ("$h", hash),
                ("$s", salt),
                ("$r", adminRoleId),
                ("$f", "Sistem Yöneticisi"),
                ("$c", AppConfig.NowDb()));
        }

        // --------------- AUDIT ---------------

        public static void InsertAudit(long? userId, string action, string entity = null, string entityId = null, string detailJson = null)
        {
            using var conn = OpenConnection();
            using var tx = conn.BeginTransaction();
            InsertAudit(conn, tx, userId, action, entity, entityId, detailJson);
            tx.Commit();
        }

        private static void InsertAudit(SqliteConnection conn, SqliteTransaction tx, long? userId, string action, string entity, string entityId, string detailJson)
        {
            Exec(conn, tx, @"
INSERT INTO AuditLogs(CreatedAt, UserId, Action, Entity, EntityId, DetailJson)
VALUES ($c, $u, $a, $e, $i, $d);",
                ("$c", AppConfig.NowDb()),
                ("$u", (object?)userId ?? DBNull.Value),
                ("$a", action),
                ("$e", (object?)entity ?? DBNull.Value),
                ("$i", (object?)entityId ?? DBNull.Value),
                ("$d", (object?)detailJson ?? DBNull.Value));
        }

        // --------------- PASSWORD ---------------

        public static string GenerateSaltBase64(int bytes)
        {
            var salt = new byte[bytes];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(salt);
            return Convert.ToBase64String(salt);
        }

        public static string HashPasswordPbkdf2Base64(string password, string saltBase64)
        {
            var salt = Convert.FromBase64String(saltBase64);
            using var pbkdf2 = new Rfc2898DeriveBytes(password, salt, 120_000, HashAlgorithmName.SHA256);
            var hash = pbkdf2.GetBytes(32);
            return Convert.ToBase64String(hash);
        }

        public static bool VerifyPassword(string password, string saltBase64, string hashBase64)
        {
            var computed = HashPasswordPbkdf2Base64(password, saltBase64);
            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(computed),
                Encoding.UTF8.GetBytes(hashBase64));
        }

        // --------------- SQL HELPERS ---------------

        private static void Exec(SqliteConnection conn, SqliteTransaction tx, string sql, params (string, object)[] p)
        {
            using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = sql;

            foreach (var (k, v) in p)
                cmd.Parameters.AddWithValue(k, v ?? DBNull.Value);

            cmd.ExecuteNonQuery();
        }

        private static long ScalarLong(SqliteConnection conn, SqliteTransaction tx, string sql, params (string, object)[] p)
        {
            using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = sql;

            foreach (var (k, v) in p)
                cmd.Parameters.AddWithValue(k, v ?? DBNull.Value);

            var result = cmd.ExecuteScalar();
            if (result == null || result == DBNull.Value) return 0;
            return Convert.ToInt64(result);
        }
    }
}
