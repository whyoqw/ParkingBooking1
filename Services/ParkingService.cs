using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Data;
using Microsoft.Data.SqlClient;
using ParkingBooking.Models;

namespace ParkingBooking.Services;

public static class ParkingService
{
    // ---------- Зоны ----------

    public static List<Zone> GetZones()
        => Db.Query("SELECT ZoneId, Name, Description FROM ParkingZones ORDER BY Name",
                    r => new Zone { ZoneId = r.GetInt32(0), Name = r.GetString(1), Description = r.Str(2) });

    public static void AddZone(string name, string? description)
    {
        try
        {
            Db.Execute("INSERT INTO ParkingZones (Name, Description) VALUES (@n, @d)",
                       Db.P("@n", name.Trim()),
                       Db.P("@d", string.IsNullOrWhiteSpace(description) ? null : description.Trim()));
        }
        catch (SqlException ex) when (ex.Number is 2627 or 2601)
        {
            throw new InvalidOperationException("Зона с таким названием уже существует.");
        }
    }

    // ---------- Места ----------

    private static Spot MapSpot(SqlDataReader r) => new()
    {
        SpotId = r.GetInt32(0),
        ZoneId = r.GetInt32(1),
        ZoneName = r.GetString(2),
        SpotNumber = r.GetString(3),
        SpotType = r.GetString(4),
        PricePerHour = r.GetDecimal(5),
        IsActive = r.GetBoolean(6)
    };

    public static List<Spot> GetSpots()
        => Db.Query(@"SELECT s.SpotId, s.ZoneId, z.Name, s.SpotNumber, s.SpotType, s.PricePerHour, s.IsActive
                      FROM ParkingSpots s JOIN ParkingZones z ON z.ZoneId = s.ZoneId
                      ORDER BY z.Name, s.SpotNumber", MapSpot);

    public static List<Spot> GetFreeSpots(DateTime start, DateTime end, int? zoneId)
        => Db.Query("EXEC sp_GetFreeSpots @s, @e, @z", MapSpot,
                    Db.P("@s", start), Db.P("@e", end), Db.PInt("@z", zoneId));

    public static void AddSpot(int zoneId, string number, string type, decimal price)
    {
        try
        {
            Db.Execute(@"INSERT INTO ParkingSpots (ZoneId, SpotNumber, SpotType, PricePerHour)
                         VALUES (@z, @n, @t, @p)",
                Db.P("@z", zoneId), Db.P("@n", number.Trim()), Db.P("@t", type), Db.P("@p", price));
        }
        catch (SqlException ex) when (ex.Number is 2627 or 2601)
        {
            throw new InvalidOperationException("В этой зоне уже есть место с таким номером.");
        }
    }

    public static void SetSpotActive(int spotId, bool active)
        => Db.Execute("UPDATE ParkingSpots SET IsActive = @a WHERE SpotId = @id",
                      Db.P("@a", active), Db.P("@id", spotId));

    public static void SetSpotPrice(int spotId, decimal price)
        => Db.Execute("UPDATE ParkingSpots SET PricePerHour = @p WHERE SpotId = @id",
                      Db.P("@p", price), Db.P("@id", spotId));

    // ---------- Бронирования ----------

    public static int CreateBooking(int userId, int vehicleId, int spotId, DateTime start, DateTime end)
    {
        using var c = Db.Open();
        using var cmd = new SqlCommand("sp_CreateBooking", c) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.Add(Db.P("@UserId", userId));
        cmd.Parameters.Add(Db.P("@VehicleId", vehicleId));
        cmd.Parameters.Add(Db.P("@SpotId", spotId));
        cmd.Parameters.Add(Db.P("@StartTime", start));
        cmd.Parameters.Add(Db.P("@EndTime", end));
        var id = new SqlParameter("@BookingId", SqlDbType.Int) { Direction = ParameterDirection.Output };
        cmd.Parameters.Add(id);
        cmd.ExecuteNonQuery();
        return (int)id.Value;
    }

    public static List<BookingInfo> GetBookings(int? userId)
        => Db.Query(@"SELECT BookingId, UserId, FullName, Apartment, PlateNumber, ZoneName, SpotNumber,
                             StartTime, EndTime, TotalPrice, Status, DisplayStatus
                      FROM vw_BookingDetails
                      WHERE (@u IS NULL OR UserId = @u)
                      ORDER BY StartTime DESC",
                    r => new BookingInfo
                    {
                        BookingId = r.GetInt32(0),
                        UserId = r.GetInt32(1),
                        FullName = r.GetString(2),
                        Apartment = r.Str(3),
                        PlateNumber = r.GetString(4),
                        ZoneName = r.GetString(5),
                        SpotNumber = r.GetString(6),
                        StartTime = r.GetDateTime(7),
                        EndTime = r.GetDateTime(8),
                        TotalPrice = r.GetDecimal(9),
                        Status = r.GetString(10),
                        DisplayStatus = r.GetString(11)
                    },
                    Db.PInt("@u", userId));

    /// <summary>Отмена: жилец может отменить только свою активную бронь, администратор — любую.</summary>
    public static bool CancelBooking(int bookingId, int userId, bool isAdmin)
        => Db.Execute(@"UPDATE Bookings SET Status = N'Cancelled'
                        WHERE BookingId = @id AND Status = N'Active' AND EndTime > SYSDATETIME()
                          AND (@admin = 1 OR UserId = @u)",
                      Db.P("@id", bookingId), Db.P("@u", userId), Db.P("@admin", isAdmin)) > 0;

    // ---------- Отчёт ----------

    public static List<ZoneReportRow> GetZoneReport(DateTime from, DateTime to)
        => Db.Query("EXEC sp_ZoneReport @f, @t",
                    r => new ZoneReportRow
                    {
                        ZoneName = r.GetString(0),
                        SpotsCount = r.GetInt32(1),
                        BookingsCount = r.GetInt32(2),
                        HoursBooked = r.GetDecimal(3),
                        Revenue = r.GetDecimal(4)
                    },
                    Db.P("@f", from), Db.P("@t", to));
}
