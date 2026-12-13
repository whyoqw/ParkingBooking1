using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using ParkingBooking.Helpers;
using ParkingBooking.Models;

namespace ParkingBooking.Services;

public static class UserService
{
    private const string Cols = "UserId, Login, FullName, Phone, Apartment, Role, IsActive";

    private static User Map(SqlDataReader r) => new()
    {
        UserId = r.GetInt32(0),
        Login = r.GetString(1),
        FullName = r.GetString(2),
        Phone = r.Str(3),
        Apartment = r.Str(4),
        Role = r.GetString(5),
        IsActive = r.GetBoolean(6)
    };

    public static User? Authenticate(string login, string password)
        => Db.Query($"SELECT {Cols} FROM Users WHERE Login = @l AND PasswordHash = @h", Map,
                    Db.P("@l", login), Db.P("@h", PasswordHasher.Hash(password))).FirstOrDefault();

    public static List<User> GetResidents()
        => Db.Query($"SELECT {Cols} FROM Users WHERE Role = N'Resident' ORDER BY FullName", Map);

    public static void AddResident(string login, string password, string fullName, string? phone, string? apartment)
    {
        try
        {
            Db.Execute(@"INSERT INTO Users (Login, PasswordHash, FullName, Phone, Apartment, Role)
                         VALUES (@l, @h, @n, @p, @a, N'Resident')",
                Db.P("@l", login), Db.P("@h", PasswordHasher.Hash(password)), Db.P("@n", fullName),
                Db.P("@p", string.IsNullOrWhiteSpace(phone) ? null : phone),
                Db.P("@a", string.IsNullOrWhiteSpace(apartment) ? null : apartment));
        }
        catch (SqlException ex) when (ex.Number is 2627 or 2601)
        {
            throw new InvalidOperationException("Пользователь с таким логином уже существует.");
        }
    }

    public static void SetActive(int userId, bool active)
        => Db.Execute("UPDATE Users SET IsActive = @a WHERE UserId = @id AND Role = N'Resident'",
                      Db.P("@a", active), Db.P("@id", userId));
}
