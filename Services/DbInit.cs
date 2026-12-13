using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace ParkingBooking.Services;

/// <summary>Создаёт базу данных при первом запуске, если её ещё нет.</summary>
public static class DbInit
{
    public static void EnsureCreated()
    {
        var b = new SqlConnectionStringBuilder(Db.ConnectionString);
        var dbName = string.IsNullOrWhiteSpace(b.InitialCatalog) ? "ParkingDb" : b.InitialCatalog;
        b.InitialCatalog = "master";

        using var c = new SqlConnection(b.ConnectionString);
        c.Open();

        using (var chk = new SqlCommand("SELECT DB_ID(@n)", c))
        {
            chk.Parameters.AddWithValue("@n", dbName);
            var r = chk.ExecuteScalar();
            if (r != null && r != DBNull.Value) return;      // база уже есть
        }

        var asm = Assembly.GetExecutingAssembly();
        var resName = asm.GetManifestResourceNames().First(n => n.EndsWith("ParkingDb.sql", StringComparison.OrdinalIgnoreCase));
        using var stream = asm.GetManifestResourceStream(resName)!;
        using var reader = new StreamReader(stream);
        var script = reader.ReadToEnd();

        foreach (var batch in Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(batch)) continue;
            using var cmd = new SqlCommand(batch, c) { CommandTimeout = 120 };
            cmd.ExecuteNonQuery();
        }
    }
}
