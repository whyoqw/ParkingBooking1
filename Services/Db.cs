using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Data;
using System.Text.Json;
using Microsoft.Data.SqlClient;

namespace ParkingBooking.Services;

/// <summary>Минимальная обёртка над ADO.NET.</summary>
public static class Db
{
    public static string ConnectionString { get; }

    static Db()
    {
        const string defaultCs = "Server=(localdb)\\MSSQLLocalDB;Database=ParkingDb;Trusted_Connection=True;TrustServerCertificate=True;";
        var path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (File.Exists(path))
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            ConnectionString = doc.RootElement.GetProperty("ConnectionString").GetString() ?? defaultCs;
        }
        else ConnectionString = defaultCs;
    }

    public static SqlConnection Open()
    {
        var c = new SqlConnection(ConnectionString);
        c.Open();
        return c;
    }

    public static SqlParameter P(string name, object? value)
    {
        var p = new SqlParameter(name, value ?? DBNull.Value);
        if (value is DateTime) p.SqlDbType = SqlDbType.DateTime2;
        return p;
    }

    public static SqlParameter PInt(string name, int? value)
        => new SqlParameter(name, SqlDbType.Int) { Value = value.HasValue ? value.Value : DBNull.Value };

    public static List<T> Query<T>(string sql, Func<SqlDataReader, T> map, params SqlParameter[] ps)
    {
        using var c = Open();
        using var cmd = new SqlCommand(sql, c);
        cmd.Parameters.AddRange(ps);
        using var r = cmd.ExecuteReader();
        var list = new List<T>();
        while (r.Read()) list.Add(map(r));
        return list;
    }

    public static int Execute(string sql, params SqlParameter[] ps)
    {
        using var c = Open();
        using var cmd = new SqlCommand(sql, c);
        cmd.Parameters.AddRange(ps);
        return cmd.ExecuteNonQuery();
    }

    public static string? Str(this SqlDataReader r, int i) => r.IsDBNull(i) ? null : r.GetString(i);
}
