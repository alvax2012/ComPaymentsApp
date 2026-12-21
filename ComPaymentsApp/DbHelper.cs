using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Data;
using System.Reflection;
using System.Text;
using System.Data.SQLite;

namespace ComPaymentsApp
{
public class DbHelper
    {
    //    private string connectionString = "Data Source=utilities.db;";

    //    public DbHelper()
    //    {
    //        InitializeDatabase();
    //    }

    //    private void InitializeDatabase()
    //    {
    //        using var connection = new SqliteConnection(connectionString);
    //        connection.Open();

    //        string sql = @"
    //        CREATE TABLE IF NOT EXISTS Providers (Id INTEGER PRIMARY KEY AUTOINCREMENT, Name TEXT);
    //        CREATE TABLE IF NOT EXISTS Services (Id INTEGER PRIMARY KEY AUTOINCREMENT, ProviderId INTEGER, Name TEXT, Tariff REAL, FOREIGN KEY(ProviderId) REFERENCES Providers(Id));
    //        CREATE TABLE IF NOT EXISTS Payments (Id INTEGER PRIMARY KEY AUTOINCREMENT, ServiceId INTEGER, Period TEXT, Consumption REAL, Total REAL, FOREIGN KEY(ServiceId) REFERENCES Services(Id));
    //    ";

    //        using var command = new SqliteCommand(sql, connection);
    //        command.ExecuteNonQuery();
    //    }

    //    public DataTable GetPaymentsView()
    //    {
    //        using var connection = new SQLiteConnection(connectionString);
    //        connection.Open();
    //        // Объединяем таблицы для красивого вывода в DataGridView
    //        string sql = @"
    //        SELECT p.Id, pr.Name as Поставщик, s.Name as Услуга, s.Tariff as Тариф, 
    //               p.Period as Период, p.Consumption as Потребление, p.Total as Сумма 
    //        FROM Payments p
    //        JOIN Services s ON p.ServiceId = s.Id
    //        JOIN Providers pr ON s.ProviderId = pr.Id
    //        ORDER BY p.Period DESC, s.Name";

    //        using var command = new SqliteCommand(sql, connection);
    //        using var adapter = new SQLiteDataAdapter(command);
    //        DataTable dt = new DataTable();
    //        adapter.Fill(dt);
    //        return dt;
    //    }

    //    public DataTable GetReport(string startPeriod, string endPeriod)
    //    {
    //        using var connection = new SqliteConnection(connectionString);
    //        connection.Open();
    //        // Отчет: суммарные расходы по услугам за период
    //        string sql = @"
    //        SELECT s.Name as Услуга, SUM(p.Total) as ИтогоРасход
    //        FROM Payments p
    //        JOIN Services s ON p.ServiceId = s.Id
    //        WHERE p.Period BETWEEN @start AND @end
    //        GROUP BY s.Name";

    //        using var command = new SqliteCommand(sql, connection);
    //        command.Parameters.AddWithValue("@start", startPeriod);
    //        command.Parameters.AddWithValue("@end", endPeriod);

    //        using var adapter = new SqliteDataAdapter(command);
    //        DataTable dt = new DataTable();
    //        adapter.Fill(dt);
    //        return dt;
    //    }

    //    // Методы для Insert/Update/Delete добавляются по аналогии с использованием SqliteCommand и параметров
    }
}
