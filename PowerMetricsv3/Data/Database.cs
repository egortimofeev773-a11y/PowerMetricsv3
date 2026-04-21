using Microsoft.Data.Sqlite;
using PowerMetricsv3.Models;
using System;
using System.Collections.Generic;
using System.IO;

namespace PowerMetricsv3.Data
{
    public static class Database
    {
        private static readonly string DbPath =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "powermetrics.db");

        private static string ConnectionString =>
            new SqliteConnectionStringBuilder
            {
                DataSource = DbPath,
                Mode = SqliteOpenMode.ReadWriteCreate
            }.ToString();

        public static void Initialize()
        {
            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();

            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText =
                """
                CREATE TABLE IF NOT EXISTS Users (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Login TEXT NOT NULL UNIQUE,
                    Password TEXT NOT NULL,
                    FullName TEXT NOT NULL,
                    Position TEXT NOT NULL,
                    Role TEXT NOT NULL,
                    IsActive INTEGER NOT NULL DEFAULT 1,
                    CreatedAt TEXT NOT NULL
                );
                """;
                cmd.ExecuteNonQuery();
            }

            // Add AvatarPath column if it doesn't exist yet
            try
            {
                using var alterCmd = connection.CreateCommand();
                alterCmd.CommandText = "ALTER TABLE Users ADD COLUMN AvatarPath TEXT NOT NULL DEFAULT '';";
                alterCmd.ExecuteNonQuery();
            }
            catch { /* column already exists */ }

            // Add LastSeen column if it doesn't exist yet
            try
            {
                using var alterCmd2 = connection.CreateCommand();
                alterCmd2.CommandText = "ALTER TABLE Users ADD COLUMN LastSeen TEXT NOT NULL DEFAULT '';";
                alterCmd2.ExecuteNonQuery();
            }
            catch { /* column already exists */ }

            if (!UserExists(connection, "admin"))
            {
                CreateUser(connection,
                    login: "admin",
                    password: "admin",
                    fullName: "Администратор системы",
                    position: "Руководитель отдела",
                    role: "Administrator",
                    isActive: true);
            }

            // Добавление 15 тестовых пользователей
            var testUsers = new[]
            {
                ("ivanrov", "password123", "Иван Роговский", "Главный финансист", "Administrator"),
                ("marialex", "pass1234", "Мария Александрова", "Старший аналитик", "Analyst"),
                ("dmitry_k", "secure456", "Дмитрий Кузнецов", "Аналитик по инвестициям", "Analyst"),
                ("olga_sm", "pass789", "Ольга Смирнова", "Начальник отдела", "Administrator"),
                ("alexei_p", "pwd2024", "Алексей Петров", "Финансовый консультант", "Analyst"),
                ("elena_v", "secure123", "Елена Волкова", "Аудитор", "Viewer"),
                ("victor_m", "pass999", "Виктор Морозов", "Экономист", "Analyst"),
                ("natalia_b", "qwerty123", "Наталья Бережная", "Специалист по отчётности", "Analyst"),
                ("sergey_g", "pass567", "Сергей Голубцов", "Начальник управления", "Administrator"),
                ("iryna_k", "secure789", "Ирина Королева", "Главный бухгалтер", "Administrator"),
                ("michael_f", "pass111", "Михаил Федоров", "Аналитик данных", "Analyst"),
                ("tatiana_p", "password777", "Татьяна Пахомова", "Инспектор отдела", "Viewer"),
                ("andrey_m", "secure222", "Андрей Музыка", "Старший экономист", "Analyst"),
                ("yulia_n", "pass333", "Юлия Новикова", "Координатор проектов", "Viewer"),
                ("leonid_s", "secure444", "Леонид Сафонов", "Консультант по финансам", "Analyst"),
            };

            foreach (var (login, password, fullName, position, role) in testUsers)
            {
                if (!UserExists(connection, login))
                {
                    CreateUser(connection, login, password, fullName, position, role, true);
                }
            }

            // ── Таблица финансовых данных ──
            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText =
                """
                CREATE TABLE IF NOT EXISTS FinancialData (
                    Id              INTEGER PRIMARY KEY AUTOINCREMENT,
                    Company         TEXT    NOT NULL,
                    Year            INTEGER NOT NULL,
                    Month           INTEGER NOT NULL,
                    CurrentAssets       REAL NOT NULL,
                    NonCurrentAssets    REAL NOT NULL,
                    Inventories         REAL NOT NULL,
                    Receivables         REAL NOT NULL,
                    Cash                REAL NOT NULL,
                    Equity              REAL NOT NULL,
                    LongTermLiabilities REAL NOT NULL,
                    ShortTermLiabilities REAL NOT NULL,
                    Revenue             REAL NOT NULL,
                    CostOfGoodsSold     REAL NOT NULL,
                    OperatingExpenses   REAL NOT NULL,
                    NetProfit           REAL NOT NULL,
                    UNIQUE(Company, Year, Month)
                );
                """;
                cmd.ExecuteNonQuery();
            }

            // ── Таблица журнала действий ──
            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText =
                """
                CREATE TABLE IF NOT EXISTS AuditLog (
                    Id        INTEGER PRIMARY KEY AUTOINCREMENT,
                    Timestamp TEXT    NOT NULL,
                    UserLogin TEXT    NOT NULL,
                    Category  TEXT    NOT NULL,
                    Action    TEXT    NOT NULL,
                    Details   TEXT    NOT NULL DEFAULT ''
                );
                """;
                cmd.ExecuteNonQuery();
            }

            // ── Таблица истории отчётов ──
            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText =
                """
                CREATE TABLE IF NOT EXISTS ReportHistory (
                    Id              INTEGER PRIMARY KEY AUTOINCREMENT,
                    Timestamp       TEXT    NOT NULL,
                    Company         TEXT    NOT NULL,
                    ReportType      TEXT    NOT NULL,
                    ReportTypeIndex INTEGER NOT NULL,
                    Period          TEXT    NOT NULL,
                    Format          TEXT    NOT NULL,
                    Summary         TEXT    NOT NULL DEFAULT '',
                    FilePath        TEXT    NOT NULL DEFAULT ''
                );
                """;
                cmd.ExecuteNonQuery();
            }

            // ── Таблица сообщений мессенджера ──
            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText =
                """
                CREATE TABLE IF NOT EXISTS Messages (
                    Id        INTEGER PRIMARY KEY AUTOINCREMENT,
                    FromLogin TEXT    NOT NULL,
                    ToLogin   TEXT    NOT NULL,
                    Text      TEXT    NOT NULL,
                    Timestamp TEXT    NOT NULL,
                    IsRead    INTEGER NOT NULL DEFAULT 0
                );
                """;
                cmd.ExecuteNonQuery();
            }

            // Add FilePath column to Messages if it doesn't exist yet
            try
            {
                using var alterMsgCmd = connection.CreateCommand();
                alterMsgCmd.CommandText = "ALTER TABLE Messages ADD COLUMN FilePath TEXT NOT NULL DEFAULT '';";
                alterMsgCmd.ExecuteNonQuery();
            }
            catch { /* column already exists */ }

            SeedFinancialData(connection);
        }

        public static bool TryLogin(string login, string password)
        {
            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();

            using var cmd = connection.CreateCommand();
            cmd.CommandText =
            """
            SELECT COUNT(1)
            FROM Users
            WHERE Login = $login
              AND Password = $password
              AND IsActive = 1;
            """;

            cmd.Parameters.AddWithValue("$login", login.Trim());
            cmd.Parameters.AddWithValue("$password", password);

            var result = Convert.ToInt32(cmd.ExecuteScalar());
            return result > 0;
        }

        public static (string FullName, string Position, string Role)? GetUserInfo(string login)
        {
            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();

            using var cmd = connection.CreateCommand();
            cmd.CommandText =
            """
            SELECT FullName, Position, Role
            FROM Users
            WHERE Login = $login;
            """;

            cmd.Parameters.AddWithValue("$login", login);

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                return (
                    reader.GetString(0),
                    reader.GetString(1),
                    reader.GetString(2)
                );
            }

            return null;
        }

        private static bool UserExists(SqliteConnection connection, string login)
        {
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT COUNT(1) FROM Users WHERE Login = $login;";
            cmd.Parameters.AddWithValue("$login", login);

            var result = Convert.ToInt32(cmd.ExecuteScalar());
            return result > 0;
        }

        private static void CreateUser(SqliteConnection connection,
            string login,
            string password,
            string fullName,
            string position,
            string role,
            bool isActive)
        {
            using var cmd = connection.CreateCommand();
            cmd.CommandText =
            """
            INSERT INTO Users (Login, Password, FullName, Position, Role, IsActive, CreatedAt)
            VALUES ($login, $password, $fullName, $position, $role, $isActive, $createdAt);
            """;

            cmd.Parameters.AddWithValue("$login", login);
            cmd.Parameters.AddWithValue("$password", password);
            cmd.Parameters.AddWithValue("$fullName", fullName);
            cmd.Parameters.AddWithValue("$position", position);
            cmd.Parameters.AddWithValue("$role", role);
            cmd.Parameters.AddWithValue("$isActive", isActive ? 1 : 0);
            cmd.Parameters.AddWithValue("$createdAt", DateTime.UtcNow.ToString("o"));

            cmd.ExecuteNonQuery();
        }

        // ── Финансовые данные ────────────────────────────────

        private static void SeedFinancialData(SqliteConnection connection)
        {
            SeedCompanyRows(connection, "ООО \"ТехноПром\"", new (int, int, double, double, double, double, double, double, double, double, double, double, double, double)[]
            {
                (2023, 1,  52000, 88000, 12000, 18000, 22000,  85000, 28000, 27000,  41000, 24600, 8200,  6100),
                (2023, 2,  53500, 88200, 12200, 18500, 22800,  86000, 28000, 27700,  42500, 25500, 8500,  6400),
                (2023, 3,  55000, 88500, 12500, 19000, 23500,  87200, 28000, 28300,  44000, 26000, 8600,  7000),
                (2023, 4,  54000, 89000, 12800, 18200, 23000,  87500, 28200, 27300,  43500, 26100, 8700,  6500),
                (2023, 5,  56000, 89200, 13000, 19200, 23800,  88500, 28200, 28500,  45000, 27000, 8800,  6900),
                (2023, 6,  57500, 89500, 13200, 19500, 24800,  89800, 28200, 29000,  46500, 27900, 9000,  7200),
                (2023, 7,  56500, 90000, 13500, 19000, 24000,  89500, 28500, 28500,  45500, 27300, 9100,  6800),
                (2023, 8,  58000, 90200, 13800, 19800, 24400,  90200, 28500, 29500,  47000, 28200, 9200,  7100),
                (2023, 9,  59500, 90500, 14000, 20000, 25500,  91500, 28500, 30000,  48500, 29100, 9300,  7500),
                (2023, 10, 58500, 91000, 14200, 19500, 24800,  91000, 28800, 29700,  47500, 28500, 9400,  7200),
                (2023, 11, 60000, 91200, 14500, 20200, 25300,  92000, 28800, 30400,  49000, 29400, 9500,  7600),
                (2023, 12, 61500, 91500, 14800, 20500, 26200,  93200, 28800, 31000,  50500, 30300, 9600,  7900),
            });

            SeedCompanyRows(connection, "АО \"ЭнергоСеть\"", new (int, int, double, double, double, double, double, double, double, double, double, double, double, double)[]
            {
                (2023, 1,   98000, 270000, 24000, 42000, 16000,  148000, 108000, 112000,  82000, 65600, 11500, 3200),
                (2023, 2,   97000, 271000, 24500, 43000, 15500,  148500, 108000, 111500,  83000, 66400, 11600, 3300),
                (2023, 3,   99000, 272000, 25000, 44000, 16000,  149500, 108500, 113000,  85000, 68000, 11800, 3400),
                (2023, 4,   96500, 273000, 24800, 43500, 14500,  149000, 109000, 111500,  84000, 67200, 12000, 3100),
                (2023, 5,  100000, 274000, 25500, 45000, 15500,  150000, 109000, 115000,  86000, 69000, 12000, 3200),
                (2023, 6,   98500, 275000, 26000, 44000, 14500,  150500, 109500, 113500,  87000, 69600, 12200, 3400),
                (2023, 7,   97500, 276000, 25500, 43500, 14500,  151000, 110000, 112500,  85500, 68400, 12300, 3100),
                (2023, 8,  101000, 276500, 26500, 45500, 15000,  151500, 110000, 116000,  88000, 70400, 12400, 3400),
                (2023, 9,   99500, 277000, 26000, 44500, 15000,  152000, 110500, 114000,  86500, 69200, 12500, 3200),
                (2023, 10,  98000, 278000, 25800, 44000, 14200,  152500, 111000, 112500,  85000, 68000, 12600, 3000),
                (2023, 11, 100500, 278500, 26200, 45000, 15300,  153000, 111000, 115000,  87500, 70000, 12700, 3200),
                (2023, 12, 102000, 279000, 26500, 45500, 16000,  154000, 111000, 116000,  89000, 71200, 12800, 3400),
            });

            SeedCompanyRows(connection, "ООО \"Монолит Строй\"", new (int, int, double, double, double, double, double, double, double, double, double, double, double, double)[]
            {
                (2023, 1,  28000, 52000, 8000, 12000, 8000,  25500, 22000, 32500,  38000, 22800, 7600, 5700),
                (2023, 2,  28500, 52200, 8200, 12500, 7800,  25800, 22000, 32900,  39000, 23400, 7800, 5900),
                (2023, 3,  29000, 52500, 8500, 12800, 7700,  26200, 22200, 33100,  40000, 24000, 7900, 6000),
                (2023, 4,  28200, 53000, 8300, 12200, 7700,  26000, 22500, 32700,  39500, 23700, 8000, 5800),
                (2023, 5,  29500, 53200, 8600, 13000, 7900,  26500, 22500, 33700,  41000, 24600, 8100, 6100),
                (2023, 6,  30000, 53500, 8800, 13200, 8000,  27000, 22500, 34000,  42000, 25200, 8200, 6300),
                (2023, 7,  29200, 54000, 8700, 12800, 7700,  26800, 23000, 33400,  41000, 24600, 8300, 6000),
                (2023, 8,  30500, 54200, 9000, 13500, 8000,  27200, 23000, 34500,  43000, 25800, 8400, 6400),
                (2023, 9,  31000, 54500, 9200, 13800, 8000,  27500, 23200, 34800,  44000, 26400, 8500, 6600),
                (2023, 10, 30200, 55000, 9000, 13200, 8000,  27300, 23500, 34400,  43500, 26100, 8600, 6400),
                (2023, 11, 31500, 55200, 9300, 14000, 8200,  27800, 23500, 35400,  45000, 27000, 8700, 6700),
                (2023, 12, 32000, 55500, 9500, 14200, 8300,  28200, 23500, 35800,  46000, 27600, 8800, 6900),
            });

            SeedCompanyRows(connection, "ПАО НК \"Роснефть\"", new (int, int, double, double, double, double, double, double, double, double, double, double, double, double)[]
            {
                (2023, 1,  580000, 2150000, 250000, 180000, 95000,   1280000, 850000, 600000,  620000, 385000, 78000, 142000),
                (2023, 2,  590000, 2155000, 255000, 185000, 98000,   1290000, 850000, 610000,  630000, 391000, 79000, 148000),
                (2023, 3,  605000, 2160000, 260000, 190000, 102000,  1305000, 850000, 615000,  645000, 398000, 80000, 155000),
                (2023, 4,  595000, 2165000, 258000, 188000, 100000,  1300000, 860000, 620000,  640000, 395000, 81000, 151000),
                (2023, 5,  610000, 2170000, 265000, 192000, 105000,  1310000, 860000, 625000,  655000, 402000, 82000, 158000),
                (2023, 6,  625000, 2175000, 270000, 195000, 108000,  1320000, 860000, 630000,  665000, 408000, 83000, 162000),
                (2023, 7,  615000, 2180000, 268000, 190000, 103000,  1315000, 870000, 625000,  650000, 400000, 84000, 156000),
                (2023, 8,  630000, 2185000, 275000, 198000, 110000,  1325000, 870000, 635000,  670000, 410000, 85000, 164000),
                (2023, 9,  645000, 2190000, 280000, 200000, 112000,  1335000, 870000, 640000,  685000, 416000, 86000, 170000),
                (2023, 10, 635000, 2195000, 278000, 197000, 108000,  1330000, 880000, 638000,  675000, 412000, 87000, 166000),
                (2023, 11, 655000, 2200000, 285000, 202000, 115000,  1340000, 880000, 645000,  690000, 418000, 88000, 172000),
                (2023, 12, 670000, 2205000, 290000, 205000, 120000,  1350000, 880000, 650000,  705000, 424000, 89000, 178000),
            });
        }

        private static void SeedCompanyRows(SqliteConnection connection, string company,
            (int y, int m, double ca, double nca, double inv, double rec, double cash,
             double eq, double ltl, double stl, double rev, double cogs, double opex, double np)[] rows)
        {
            using var checkCmd = connection.CreateCommand();
            checkCmd.CommandText = "SELECT COUNT(1) FROM FinancialData WHERE Company = $company;";
            checkCmd.Parameters.AddWithValue("$company", company);
            if (Convert.ToInt32(checkCmd.ExecuteScalar()) > 0) return;

            foreach (var r in rows)
            {
                using var cmd = connection.CreateCommand();
                cmd.CommandText =
                """
                INSERT INTO FinancialData
                    (Company, Year, Month, CurrentAssets, NonCurrentAssets, Inventories, Receivables, Cash,
                     Equity, LongTermLiabilities, ShortTermLiabilities, Revenue, CostOfGoodsSold, OperatingExpenses, NetProfit)
                VALUES
                    ($company, $year, $month, $ca, $nca, $inv, $rec, $cash,
                     $eq, $ltl, $stl, $rev, $cogs, $opex, $np);
                """;
                cmd.Parameters.AddWithValue("$company", company);
                cmd.Parameters.AddWithValue("$year", r.y);
                cmd.Parameters.AddWithValue("$month", r.m);
                cmd.Parameters.AddWithValue("$ca", r.ca);
                cmd.Parameters.AddWithValue("$nca", r.nca);
                cmd.Parameters.AddWithValue("$inv", r.inv);
                cmd.Parameters.AddWithValue("$rec", r.rec);
                cmd.Parameters.AddWithValue("$cash", r.cash);
                cmd.Parameters.AddWithValue("$eq", r.eq);
                cmd.Parameters.AddWithValue("$ltl", r.ltl);
                cmd.Parameters.AddWithValue("$stl", r.stl);
                cmd.Parameters.AddWithValue("$rev", r.rev);
                cmd.Parameters.AddWithValue("$cogs", r.cogs);
                cmd.Parameters.AddWithValue("$opex", r.opex);
                cmd.Parameters.AddWithValue("$np", r.np);
                cmd.ExecuteNonQuery();
            }
        }

        // ── Запросы финансовых данных ─────────────────────

        public static List<string> GetCompanies()
        {
            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT DISTINCT Company FROM FinancialData ORDER BY Company;";
            var list = new List<string>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read()) list.Add(reader.GetString(0));
            return list;
        }

        public static List<FinancialPeriod> GetFinancialPeriods(string company)
        {
            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();
            using var cmd = connection.CreateCommand();
            cmd.CommandText =
            """
            SELECT Company, Year, Month, CurrentAssets, NonCurrentAssets, Inventories, Receivables, Cash,
                   Equity, LongTermLiabilities, ShortTermLiabilities, Revenue, CostOfGoodsSold, OperatingExpenses, NetProfit
            FROM FinancialData
            WHERE Company = $company
            ORDER BY Year, Month;
            """;
            cmd.Parameters.AddWithValue("$company", company);

            var list = new List<FinancialPeriod>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new FinancialPeriod
                {
                    Company = reader.GetString(0),
                    Year = reader.GetInt32(1),
                    Month = reader.GetInt32(2),
                    CurrentAssets = reader.GetDouble(3),
                    NonCurrentAssets = reader.GetDouble(4),
                    Inventories = reader.GetDouble(5),
                    Receivables = reader.GetDouble(6),
                    Cash = reader.GetDouble(7),
                    Equity = reader.GetDouble(8),
                    LongTermLiabilities = reader.GetDouble(9),
                    ShortTermLiabilities = reader.GetDouble(10),
                    Revenue = reader.GetDouble(11),
                    CostOfGoodsSold = reader.GetDouble(12),
                    OperatingExpenses = reader.GetDouble(13),
                    NetProfit = reader.GetDouble(14)
                });
            }
            return list;
        }

        public static FinancialPeriod? GetFinancialPeriod(string company, int year, int month)
        {
            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();
            using var cmd = connection.CreateCommand();
            cmd.CommandText =
            """
            SELECT Company, Year, Month, CurrentAssets, NonCurrentAssets, Inventories, Receivables, Cash,
                   Equity, LongTermLiabilities, ShortTermLiabilities, Revenue, CostOfGoodsSold, OperatingExpenses, NetProfit
            FROM FinancialData
            WHERE Company = $company AND Year = $year AND Month = $month;
            """;
            cmd.Parameters.AddWithValue("$company", company);
            cmd.Parameters.AddWithValue("$year", year);
            cmd.Parameters.AddWithValue("$month", month);

            using var reader = cmd.ExecuteReader();
            if (!reader.Read()) return null;

            return new FinancialPeriod
            {
                Company = reader.GetString(0),
                Year = reader.GetInt32(1),
                Month = reader.GetInt32(2),
                CurrentAssets = reader.GetDouble(3),
                NonCurrentAssets = reader.GetDouble(4),
                Inventories = reader.GetDouble(5),
                Receivables = reader.GetDouble(6),
                Cash = reader.GetDouble(7),
                Equity = reader.GetDouble(8),
                LongTermLiabilities = reader.GetDouble(9),
                ShortTermLiabilities = reader.GetDouble(10),
                Revenue = reader.GetDouble(11),
                CostOfGoodsSold = reader.GetDouble(12),
                OperatingExpenses = reader.GetDouble(13),
                NetProfit = reader.GetDouble(14)
            };
        }

        // ── Управление пользователями ────────────────────

        public static List<(int Id, string Login, string FullName, string Position, string Role, bool IsActive, DateTime CreatedAt)> GetAllUsers()
        {
            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT Id, Login, FullName, Position, Role, IsActive, CreatedAt FROM Users ORDER BY Id;";
            var list = new List<(int, string, string, string, string, bool, DateTime)>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add((
                    reader.GetInt32(0),
                    reader.GetString(1),
                    reader.GetString(2),
                    reader.GetString(3),
                    reader.GetString(4),
                    reader.GetInt32(5) == 1,
                    DateTime.TryParse(reader.GetString(6), out var dt) ? dt : DateTime.MinValue
                ));
            }
            return list;
        }

        public static bool AddUser(string login, string password, string fullName, string position, string role)
        {
            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();
            if (UserExists(connection, login)) return false;
            CreateUser(connection, login, password, fullName, position, role, true);
            return true;
        }

        public static void DeleteUser(int id)
        {
            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "DELETE FROM Users WHERE Id = $id;";
            cmd.Parameters.AddWithValue("$id", id);
            cmd.ExecuteNonQuery();
        }

        public static void ToggleUserActive(int id)
        {
            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "UPDATE Users SET IsActive = CASE WHEN IsActive = 1 THEN 0 ELSE 1 END WHERE Id = $id;";
            cmd.Parameters.AddWithValue("$id", id);
            cmd.ExecuteNonQuery();
        }

        public static string? GetUserAvatar(string login)
        {
            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT AvatarPath FROM Users WHERE Login = $login;";
            cmd.Parameters.AddWithValue("$login", login);
            var result = cmd.ExecuteScalar() as string;
            return string.IsNullOrEmpty(result) ? null : result;
        }

        public static void UpdateUserAvatar(string login, string avatarPath)
        {
            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "UPDATE Users SET AvatarPath = $path WHERE Login = $login;";
            cmd.Parameters.AddWithValue("$path", avatarPath);
            cmd.Parameters.AddWithValue("$login", login);
            cmd.ExecuteNonQuery();
        }

        public static string? GetUserAvatarById(int id)
        {
            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT AvatarPath FROM Users WHERE Id = $id;";
            cmd.Parameters.AddWithValue("$id", id);
            var result = cmd.ExecuteScalar() as string;
            return string.IsNullOrEmpty(result) ? null : result;
        }

        // ── Управление финансовыми данными ───────────────

        public static bool AddFinancialPeriod(FinancialPeriod p)
        {
            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();
            using var cmd = connection.CreateCommand();
            cmd.CommandText =
            """
            INSERT OR REPLACE INTO FinancialData
                (Company, Year, Month, CurrentAssets, NonCurrentAssets, Inventories, Receivables, Cash,
                 Equity, LongTermLiabilities, ShortTermLiabilities, Revenue, CostOfGoodsSold, OperatingExpenses, NetProfit)
            VALUES
                ($company, $year, $month, $ca, $nca, $inv, $rec, $cash,
                 $eq, $ltl, $stl, $rev, $cogs, $opex, $np);
            """;
            cmd.Parameters.AddWithValue("$company", p.Company);
            cmd.Parameters.AddWithValue("$year", p.Year);
            cmd.Parameters.AddWithValue("$month", p.Month);
            cmd.Parameters.AddWithValue("$ca", p.CurrentAssets);
            cmd.Parameters.AddWithValue("$nca", p.NonCurrentAssets);
            cmd.Parameters.AddWithValue("$inv", p.Inventories);
            cmd.Parameters.AddWithValue("$rec", p.Receivables);
            cmd.Parameters.AddWithValue("$cash", p.Cash);
            cmd.Parameters.AddWithValue("$eq", p.Equity);
            cmd.Parameters.AddWithValue("$ltl", p.LongTermLiabilities);
            cmd.Parameters.AddWithValue("$stl", p.ShortTermLiabilities);
            cmd.Parameters.AddWithValue("$rev", p.Revenue);
            cmd.Parameters.AddWithValue("$cogs", p.CostOfGoodsSold);
            cmd.Parameters.AddWithValue("$opex", p.OperatingExpenses);
            cmd.Parameters.AddWithValue("$np", p.NetProfit);
            return cmd.ExecuteNonQuery() > 0;
        }

        public static bool DeleteFinancialPeriod(string company, int year, int month)
        {
            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "DELETE FROM FinancialData WHERE Company = $company AND Year = $year AND Month = $month;";
            cmd.Parameters.AddWithValue("$company", company);
            cmd.Parameters.AddWithValue("$year", year);
            cmd.Parameters.AddWithValue("$month", month);
            return cmd.ExecuteNonQuery() > 0;
        }

        public static int GetFinancialDataCount()
        {
            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT COUNT(1) FROM FinancialData;";
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        // ═══════════════ Audit Log ═══════════════

        public static void LogAction(string userLogin, string category, string action, string details = "")
        {
            try
            {
                using var connection = new SqliteConnection(ConnectionString);
                connection.Open();
                using var cmd = connection.CreateCommand();
                cmd.CommandText =
                """
                INSERT INTO AuditLog (Timestamp, UserLogin, Category, Action, Details)
                VALUES ($ts, $user, $cat, $action, $details);
                """;
                cmd.Parameters.AddWithValue("$ts", DateTime.Now.ToString("o"));
                cmd.Parameters.AddWithValue("$user", userLogin ?? "system");
                cmd.Parameters.AddWithValue("$cat", category);
                cmd.Parameters.AddWithValue("$action", action);
                cmd.Parameters.AddWithValue("$details", details ?? "");
                cmd.ExecuteNonQuery();
            }
            catch { /* аудит не должен прерывать основной поток */ }
        }

        public static List<AuditLogEntry> GetAuditLogs(
            string? filterUser = null,
            string? filterCategory = null,
            DateTime? from = null,
            DateTime? to = null,
            int limit = 500)
        {
            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();
            using var cmd = connection.CreateCommand();

            var where = new List<string>();
            if (!string.IsNullOrEmpty(filterUser) && filterUser != "Все")
            {
                where.Add("UserLogin = $user");
                cmd.Parameters.AddWithValue("$user", filterUser);
            }
            if (!string.IsNullOrEmpty(filterCategory) && filterCategory != "Все")
            {
                where.Add("Category = $cat");
                cmd.Parameters.AddWithValue("$cat", filterCategory);
            }
            if (from.HasValue)
            {
                where.Add("Timestamp >= $from");
                cmd.Parameters.AddWithValue("$from", from.Value.ToString("o"));
            }
            if (to.HasValue)
            {
                where.Add("Timestamp <= $to");
                cmd.Parameters.AddWithValue("$to", to.Value.Date.AddDays(1).ToString("o"));
            }

            var whereClause = where.Count > 0 ? "WHERE " + string.Join(" AND ", where) : "";
            cmd.CommandText = $"SELECT Id, Timestamp, UserLogin, Category, Action, Details FROM AuditLog {whereClause} ORDER BY Id DESC LIMIT $limit;";
            cmd.Parameters.AddWithValue("$limit", limit);

            var list = new List<AuditLogEntry>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new AuditLogEntry
                {
                    Id = reader.GetInt32(0),
                    Timestamp = DateTime.TryParse(reader.GetString(1), out var dt) ? dt : DateTime.MinValue,
                    UserLogin = reader.GetString(2),
                    Category = reader.GetString(3),
                    Action = reader.GetString(4),
                    Details = reader.GetString(5)
                });
            }
            return list;
        }

        public static (int Total, int Today, int UniqueUsers) GetAuditLogStats()
        {
            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();

            int total, today, unique;

            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText = "SELECT COUNT(1) FROM AuditLog;";
                total = Convert.ToInt32(cmd.ExecuteScalar());
            }
            using (var cmd = connection.CreateCommand())
            {
                var todayStart = DateTime.Today.ToString("o");
                cmd.CommandText = "SELECT COUNT(1) FROM AuditLog WHERE Timestamp >= $ts;";
                cmd.Parameters.AddWithValue("$ts", todayStart);
                today = Convert.ToInt32(cmd.ExecuteScalar());
            }
            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText = "SELECT COUNT(DISTINCT UserLogin) FROM AuditLog;";
                unique = Convert.ToInt32(cmd.ExecuteScalar());
            }

            return (total, today, unique);
        }

        public static List<string> GetAuditLogUsers()
        {
            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT DISTINCT UserLogin FROM AuditLog ORDER BY UserLogin;";
            var list = new List<string>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                list.Add(reader.GetString(0));
            return list;
        }

        public static void ClearAuditLog()
        {
            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "DELETE FROM AuditLog;";
            cmd.ExecuteNonQuery();
        }

        // ═══════════════ Report History ═══════════════

        public static void SaveReportHistory(ReportHistoryEntry entry)
        {
            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();
            using var cmd = connection.CreateCommand();
            cmd.CommandText =
            """
            INSERT INTO ReportHistory (Timestamp, Company, ReportType, ReportTypeIndex, Period, Format, Summary, FilePath)
            VALUES ($ts, $company, $type, $typeIdx, $period, $fmt, $summary, $path);
            """;
            cmd.Parameters.AddWithValue("$ts", entry.Timestamp.ToString("o"));
            cmd.Parameters.AddWithValue("$company", entry.Company);
            cmd.Parameters.AddWithValue("$type", entry.ReportType);
            cmd.Parameters.AddWithValue("$typeIdx", entry.ReportTypeIndex);
            cmd.Parameters.AddWithValue("$period", entry.Period);
            cmd.Parameters.AddWithValue("$fmt", entry.Format);
            cmd.Parameters.AddWithValue("$summary", entry.Summary);
            cmd.Parameters.AddWithValue("$path", entry.FilePath);
            cmd.ExecuteNonQuery();
        }

        public static List<ReportHistoryEntry> GetReportHistory(int limit = 200)
        {
            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT Id, Timestamp, Company, ReportType, ReportTypeIndex, Period, Format, Summary, FilePath FROM ReportHistory ORDER BY Id DESC LIMIT $limit;";
            cmd.Parameters.AddWithValue("$limit", limit);

            var list = new List<ReportHistoryEntry>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new ReportHistoryEntry
                {
                    Id = reader.GetInt32(0),
                    Timestamp = DateTime.TryParse(reader.GetString(1), out var dt) ? dt : DateTime.MinValue,
                    Company = reader.GetString(2),
                    ReportType = reader.GetString(3),
                    ReportTypeIndex = reader.GetInt32(4),
                    Period = reader.GetString(5),
                    Format = reader.GetString(6),
                    Summary = reader.GetString(7),
                    FilePath = reader.GetString(8)
                });
            }
            return list;
        }

        public static void ClearReportHistory()
        {
            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "DELETE FROM ReportHistory;";
            cmd.ExecuteNonQuery();
        }

        // ═══════════════ Messenger ═══════════════

        public static void SendMessage(string fromLogin, string toLogin, string text, string? filePath = null)
        {
            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();
            using var cmd = connection.CreateCommand();
            cmd.CommandText =
            """
            INSERT INTO Messages (FromLogin, ToLogin, Text, Timestamp, IsRead, FilePath)
            VALUES ($from, $to, $text, $ts, 0, $file);
            """;
            cmd.Parameters.AddWithValue("$from", fromLogin);
            cmd.Parameters.AddWithValue("$to", toLogin);
            cmd.Parameters.AddWithValue("$text", text);
            cmd.Parameters.AddWithValue("$ts", DateTime.Now.ToString("o"));
            cmd.Parameters.AddWithValue("$file", filePath ?? "");
            cmd.ExecuteNonQuery();
        }

        public static List<ChatMessage> GetMessages(string login1, string login2, int limit = 500)
        {
            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();
            using var cmd = connection.CreateCommand();
            cmd.CommandText =
            """
            SELECT Id, FromLogin, ToLogin, Text, Timestamp, IsRead, FilePath
            FROM Messages
            WHERE (FromLogin = $l1 AND ToLogin = $l2)
               OR (FromLogin = $l2 AND ToLogin = $l1)
            ORDER BY Id ASC
            LIMIT $limit;
            """;
            cmd.Parameters.AddWithValue("$l1", login1);
            cmd.Parameters.AddWithValue("$l2", login2);
            cmd.Parameters.AddWithValue("$limit", limit);

            var list = new List<ChatMessage>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new ChatMessage
                {
                    Id = reader.GetInt32(0),
                    FromLogin = reader.GetString(1),
                    ToLogin = reader.GetString(2),
                    Text = reader.GetString(3),
                    Timestamp = DateTime.TryParse(reader.GetString(4), out var dt) ? dt : DateTime.MinValue,
                    IsRead = reader.GetInt32(5) == 1,
                    FilePath = reader.IsDBNull(6) ? "" : reader.GetString(6)
                });
            }
            return list;
        }

        public static void MarkMessagesAsRead(string fromLogin, string toLogin)
        {
            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "UPDATE Messages SET IsRead = 1 WHERE FromLogin = $from AND ToLogin = $to AND IsRead = 0;";
            cmd.Parameters.AddWithValue("$from", fromLogin);
            cmd.Parameters.AddWithValue("$to", toLogin);
            cmd.ExecuteNonQuery();
        }

        public static void UpdateMessageText(int messageId, string newText)
        {
            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "UPDATE Messages SET Text = $text WHERE Id = $id;";
            cmd.Parameters.AddWithValue("$text", newText);
            cmd.Parameters.AddWithValue("$id", messageId);
            cmd.ExecuteNonQuery();
        }

        public static void DeleteMessage(int messageId)
        {
            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "DELETE FROM Messages WHERE Id = $id;";
            cmd.Parameters.AddWithValue("$id", messageId);
            cmd.ExecuteNonQuery();
        }

        public static int GetUnreadCount(string login, string? fromLogin = null)
        {
            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();
            using var cmd = connection.CreateCommand();
            if (fromLogin != null)
            {
                cmd.CommandText = "SELECT COUNT(1) FROM Messages WHERE ToLogin = $to AND FromLogin = $from AND IsRead = 0;";
                cmd.Parameters.AddWithValue("$from", fromLogin);
            }
            else
            {
                cmd.CommandText = "SELECT COUNT(1) FROM Messages WHERE ToLogin = $to AND IsRead = 0;";
            }
            cmd.Parameters.AddWithValue("$to", login);
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        public static List<(string Login, string FullName, string Role, string LastMessage, DateTime LastTime, int Unread)> GetConversations(string login)
        {
            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();

            // Get distinct partners
            using var cmd = connection.CreateCommand();
            cmd.CommandText =
            """
            SELECT DISTINCT Partner FROM (
                SELECT ToLogin AS Partner FROM Messages WHERE FromLogin = $login
                UNION
                SELECT FromLogin AS Partner FROM Messages WHERE ToLogin = $login
            ) ORDER BY Partner;
            """;
            cmd.Parameters.AddWithValue("$login", login);

            var partners = new List<string>();
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                    partners.Add(reader.GetString(0));
            }

            var result = new List<(string, string, string, string, DateTime, int)>();
            foreach (var partner in partners)
            {
                // get user info
                var info = GetUserInfo(partner);
                string fullName = info?.FullName ?? partner;
                string role = info?.Role ?? "";

                // last message
                using var lastCmd = connection.CreateCommand();
                lastCmd.CommandText =
                """
                SELECT Text, Timestamp FROM Messages
                WHERE (FromLogin = $l1 AND ToLogin = $l2) OR (FromLogin = $l2 AND ToLogin = $l1)
                ORDER BY Id DESC LIMIT 1;
                """;
                lastCmd.Parameters.AddWithValue("$l1", login);
                lastCmd.Parameters.AddWithValue("$l2", partner);
                string lastMsg = "";
                DateTime lastTime = DateTime.MinValue;
                using (var r = lastCmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        lastMsg = r.GetString(0);
                        lastTime = DateTime.TryParse(r.GetString(1), out var t) ? t : DateTime.MinValue;
                    }
                }

                // unread count
                using var unreadCmd = connection.CreateCommand();
                unreadCmd.CommandText = "SELECT COUNT(1) FROM Messages WHERE FromLogin = $from AND ToLogin = $to AND IsRead = 0;";
                unreadCmd.Parameters.AddWithValue("$from", partner);
                unreadCmd.Parameters.AddWithValue("$to", login);
                int unread = Convert.ToInt32(unreadCmd.ExecuteScalar());

                result.Add((partner, fullName, role, lastMsg, lastTime, unread));
            }

            // Sort by last message time descending
            result.Sort((a, b) => b.Item5.CompareTo(a.Item5));
            return result;
        }

        // ═══════════════ Online Status ═══════════════

        public static void UpdateLastSeen(string login)
        {
            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "UPDATE Users SET LastSeen = $ts WHERE Login = $login;";
            cmd.Parameters.AddWithValue("$ts", DateTime.Now.ToString("o"));
            cmd.Parameters.AddWithValue("$login", login);
            cmd.ExecuteNonQuery();
        }

        public static DateTime? GetLastSeen(string login)
        {
            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT LastSeen FROM Users WHERE Login = $login;";
            cmd.Parameters.AddWithValue("$login", login);
            var result = cmd.ExecuteScalar() as string;
            if (string.IsNullOrEmpty(result)) return null;
            return DateTime.TryParse(result, out var dt) ? dt : null;
        }
    }
}
