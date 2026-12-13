using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using ParkingBooking.Models;

namespace ParkingBooking.Services;

public static class VehicleService
{
    private static Vehicle Map(SqlDataReader r) => new()
    {
        VehicleId = r.GetInt32(0),
        UserId = r.GetInt32(1),
        PlateNumber = r.GetString(2),
        Brand = r.GetString(3),
        Model = r.GetString(4),
        Color = r.Str(5)
    };

    public static List<Vehicle> GetByUser(int userId)
        => Db.Query("SELECT VehicleId, UserId, PlateNumber, Brand, Model, Color FROM Vehicles WHERE UserId = @u ORDER BY PlateNumber",
                    Map, Db.P("@u", userId));

    public static void Add(int userId, string plate, string brand, string model, string? color)
    {
        try
        {
            Db.Execute(@"INSERT INTO Vehicles (UserId, PlateNumber, Brand, Model, Color)
                         VALUES (@u, @p, @b, @m, @c)",
                Db.P("@u", userId), Db.P("@p", plate.Trim().ToUpperInvariant()),
                Db.P("@b", brand.Trim()), Db.P("@m", model.Trim()),
                Db.P("@c", string.IsNullOrWhiteSpace(color) ? null : color.Trim()));
        }
        catch (SqlException ex) when (ex.Number is 2627 or 2601)
        {
            throw new InvalidOperationException("Автомобиль с таким номером уже зарегистрирован.");
        }
    }

    public static void Delete(int vehicleId, int userId)
    {
        try
        {
            Db.Execute("DELETE FROM Vehicles WHERE VehicleId = @id AND UserId = @u",
                       Db.P("@id", vehicleId), Db.P("@u", userId));
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            throw new InvalidOperationException("Нельзя удалить автомобиль, по которому есть бронирования.");
        }
    }
}
