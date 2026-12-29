using System;
using System.Collections.Generic;
using System.Text;

namespace ComPaymentsApp
{
    using System;
    using System.Data;
    using System.Data.SQLite;
    using System.Diagnostics.Metrics;
    using System.Security.Cryptography.Xml;
    using System.Windows.Forms;
    using static System.Net.Mime.MediaTypeNames;

    public static class Db
    {
        private static readonly string ConnString =
            "Data Source=utilities.db;Version=3;Foreign Keys=True;";

        // Инициализация: создаём базу и наполняем справочники при первом запуске
        public static void Init()
        {
            using (var conn = new SQLiteConnection(ConnString))
            {
                conn.Open();
                string schema = @"
                    CREATE TABLE IF NOT EXISTS Providers (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        Name TEXT NOT NULL, Phone TEXT);

                    CREATE TABLE IF NOT EXISTS Services (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        Name TEXT NOT NULL, Unit TEXT);

                    CREATE TABLE IF NOT EXISTS Tariffs (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        ProviderId INTEGER NOT NULL,
                        ServiceId  INTEGER NOT NULL,
                        Price REAL NOT NULL,
                        ValidFrom TEXT NOT NULL);

                    CREATE TABLE IF NOT EXISTS Payments (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        PayDate TEXT NOT NULL,
                        ApartmentId INTEGER NOT NULL,
                        ProviderId INTEGER NOT NULL,
                        ServiceId INTEGER NOT NULL,
                        Quantity REAL NOT NULL,
                        Sum REAL NOT NULL,
                        Comment TEXT,
                        Period TEXT);

                     CREATE TABLE IF NOT EXISTS Apartments (
                        Id        INTEGER PRIMARY KEY AUTOINCREMENT,
                        Address   TEXT NOT NULL,
                        Owner     TEXT,                        -- ФИО собственника (необязательно)
                        Area      REAL,                        -- площадь, м² (для расчёта отопления)
                        Persons   INTEGER                      -- число проживающих (для нормативных начислений)
                        );


                     CREATE TABLE IF NOT EXISTS Accounts (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        ApartmentId INTEGER NOT NULL REFERENCES Apartments(Id),
                        ProviderId INTEGER NOT NULL REFERENCES Providers(Id),
                        ServiceId INTEGER NOT NULL REFERENCES Services(Id),
                        AccountNumber TEXT NOT NULL
                        );

                     CREATE TABLE IF NOT EXISTS Meters(
                         Id INTEGER PRIMARY KEY AUTOINCREMENT,
                         ApartmentId INTEGER NOT NULL REFERENCES Apartments(Id),
                         ServiceId INTEGER NOT NULL REFERENCES Services(Id),
                         MeterNumber TEXT,                 --заводской номер
                         InstallDate  TEXT,                 --дата установки
                         InitialValue REAL DEFAULT 0,       --показание на момент установки
                         IsActive     INTEGER DEFAULT 1-- 1 = действует, 0 = заменён / снят
                         );

                       CREATE TABLE IF NOT EXISTS MeterReadings(
                         Id INTEGER PRIMARY KEY AUTOINCREMENT,
                         MeterId INTEGER NOT NULL REFERENCES Meters(Id),
                         ReadingDate TEXT NOT NULL,
                         Value REAL NOT NULL);
                      
                       CREATE TABLE IF NOT EXISTS PaymentsMade (
                            Id          INTEGER PRIMARY KEY AUTOINCREMENT,
                            PayDate     TEXT NOT NULL,
                            ApartmentId INTEGER NOT NULL REFERENCES Apartments(Id),
                            ProviderId  INTEGER NOT NULL REFERENCES Providers(Id),
                            ServiceId   INTEGER NOT NULL REFERENCES Services(Id),
                            Sum         REAL NOT NULL,
                            Comment     TEXT);

                        CREATE TABLE IF NOT EXISTS OpeningBalances (
                            Id          INTEGER PRIMARY KEY AUTOINCREMENT,
                            ApartmentId INTEGER NOT NULL REFERENCES Apartments(Id),
                            ProviderId  INTEGER NOT NULL REFERENCES Providers(Id),
                            ServiceId   INTEGER NOT NULL REFERENCES Services(Id),
                            Balance     REAL NOT NULL,      -- долг > 0, переплата < 0
                            Comment     TEXT);
                ";

                using (var cmd = new SQLiteCommand(schema, conn)) cmd.ExecuteNonQuery();

                // Демо-данные, если справочники пусты
                if (Convert.ToInt64(new SQLiteCommand("SELECT COUNT(*) FROM Providers", conn).ExecuteScalar()) == 0)
                {
                    string seed = @"
                        INSERT INTO Providers (Name, Phone) VALUES
                         ('МУП «Водоканал»', '8(301)222-33-44'),
                         ('Россети ФСК', '8-800-220-02-20'),
                         ('Единая теплоснабжающая компания', '');
                        INSERT INTO Services (Name, Unit) VALUES
                         ('Холодное водоснабжение','м³'),
                         ('Горячее водоснабжение','м³'),
                         ('Электроэнергия','кВт·ч'),
                         ('Отопление','Гкал');
                        INSERT INTO Tariffs (ProviderId, ServiceId, Price, ValidFrom) VALUES
                         (1,1,52.50,'2025-01-01'), (1,2,185.30,'2025-01-01'),
                         (2,3,4.85,'2025-01-01'), (3,4,1965.00,'2025-01-01');";
                    using (var cmd = new SQLiteCommand(seed, conn)) cmd.ExecuteNonQuery();
                }

                if (Convert.ToInt64(new SQLiteCommand("SELECT COUNT(*) FROM Apartments", conn).ExecuteScalar()) == 0)
                {
                    string seed = @"
                    INSERT INTO Apartments (Address, Owner, Area, Persons) VALUES
                     ('ул. Ленина, д. 5, кв. 12', 'Иванов И.И.', 56.4, 3),
                     ('ул. Ленина, д. 5, кв. 14', '', 44.0, 1);";
                     using (var cmd = new SQLiteCommand(seed, conn)) cmd.ExecuteNonQuery();
                                    
                }
            }
        }

        public static DataTable Query(string sql, params SQLiteParameter[] p)
        {
            //using (var conn = new SQLiteConnection(ConnString))
            //{
            //    conn.Open();
            //    using (var cmd = new SQLiteCommand(sql, conn))
            //    {
            //        if (p != null) cmd.Parameters.AddRange(p);
            //        var dt = new DataTable();
            //        using (var r = cmd.ExecuteReader()) dt.Load(r);
            //        return dt;
            //    }
            //}
            try
            {
                using (var conn = new SQLiteConnection(ConnString))
                {
                    conn.Open();
                    using (var cmd = new SQLiteCommand(sql, conn))
                    {
                        if (p != null) cmd.Parameters.AddRange(p);
                        var dt = new DataTable();
                        using (var r = cmd.ExecuteReader()) dt.Load(r);
                        return dt;
                    }
                }
            }
            catch (SQLiteException)
            {
                System.Diagnostics.Debug.WriteLine("=== СЛОМАННЫЙ SQL ===\n" + sql + "\n=====");
                throw;
            }
        }

        public static object Scalar(string sql, params SQLiteParameter[] p)
        {
            using (var conn = new SQLiteConnection(ConnString))
            {
                conn.Open();
                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    if (p != null) cmd.Parameters.AddRange(p);
                    return cmd.ExecuteScalar();
                }
            }
        }

        public static int Execute(string sql, params SQLiteParameter[] p)
        {
            using (var conn = new SQLiteConnection(ConnString))
            {
                conn.Open();
                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    if (p != null) cmd.Parameters.AddRange(p);
                    return cmd.ExecuteNonQuery();
                }
            }
        }
    }

}
