using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
namespace ParkingBooking.Models;

public record Option(string Value, string Text);

public class User
{
    public int UserId { get; set; }
    public string Login { get; set; } = "";
    public string FullName { get; set; } = "";
    public string? Phone { get; set; }
    public string? Apartment { get; set; }
    public string Role { get; set; } = "Resident";
    public bool IsActive { get; set; }

    public bool IsAdmin => Role == "Admin";
    public string StatusText => IsActive ? "Активен" : "Заблокирован";
}

public class Vehicle
{
    public int VehicleId { get; set; }
    public int UserId { get; set; }
    public string PlateNumber { get; set; } = "";
    public string Brand { get; set; } = "";
    public string Model { get; set; } = "";
    public string? Color { get; set; }

    public string Display => $"{PlateNumber} — {Brand} {Model}";
}

public class Zone
{
    public int ZoneId { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
}

public class Spot
{
    public static readonly Option[] Types =
    {
        new("Standard", "Обычное"),
        new("Electric", "С зарядкой"),
        new("Disabled", "Для маломобильных")
    };

    public int SpotId { get; set; }
    public int ZoneId { get; set; }
    public string ZoneName { get; set; } = "";
    public string SpotNumber { get; set; } = "";
    public string SpotType { get; set; } = "Standard";
    public decimal PricePerHour { get; set; }
    public bool IsActive { get; set; }

    public string TypeText => Types.FirstOrDefault(t => t.Value == SpotType)?.Text ?? SpotType;
    public string ActiveText => IsActive ? "Доступно" : "Отключено";
}

public class BookingInfo
{
    public int BookingId { get; set; }
    public int UserId { get; set; }
    public string FullName { get; set; } = "";
    public string? Apartment { get; set; }
    public string PlateNumber { get; set; } = "";
    public string ZoneName { get; set; } = "";
    public string SpotNumber { get; set; } = "";
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public decimal TotalPrice { get; set; }
    public string Status { get; set; } = "";
    public string DisplayStatus { get; set; } = "";

    public bool CanCancel => Status == "Active" && EndTime > DateTime.Now;
}

public class ZoneReportRow
{
    public string ZoneName { get; set; } = "";
    public int SpotsCount { get; set; }
    public int BookingsCount { get; set; }
    public decimal HoursBooked { get; set; }
    public decimal Revenue { get; set; }
}
