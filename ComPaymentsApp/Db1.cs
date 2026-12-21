using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Data.Sqlite;

namespace ComPaymentsApp
{
    

    public static class Db1
    {
        private static readonly string Cs =
            $"Data Source={Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "utilities.db")}";

        public static SqliteConnection Open()
        {
            var con = new SqliteConnection(Cs);
            con.Open();
            return con;
        }

        public static void Init()
        {
            using var con = Open();
            using var cmd = con.CreateCommand();
            cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS Providers (...);  -- скрипты выше
            CREATE TABLE IF NOT EXISTS Tariffs (...);
            CREATE TABLE IF NOT EXISTS Payments (...);
            """;
            cmd.ExecuteNonQuery();
        }
    }
}
