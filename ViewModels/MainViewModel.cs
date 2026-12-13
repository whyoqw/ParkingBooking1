using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ParkingBooking.Helpers;

namespace ParkingBooking.ViewModels;

public class MainViewModel : ObservableObject
{
    public bool IsAdmin { get; }
    public bool IsResident => !IsAdmin;
    public string Greeting { get; }
    public string BookingsHeader => IsAdmin ? "Все бронирования" : "Мои бронирования";

    public NewBookingViewModel? NewBooking { get; }
    public VehiclesViewModel? Vehicles { get; }
    public BookingsViewModel Bookings { get; }
    public SpotsViewModel? Spots { get; }
    public ResidentsViewModel? Residents { get; }
    public ReportViewModel? Report { get; }

    public MainViewModel()
    {
        var user = Session.CurrentUser;
        IsAdmin = user.IsAdmin;
        Greeting = IsAdmin
            ? $"{user.FullName} (администратор)"
            : $"{user.FullName}, кв. {user.Apartment}";

        Bookings = new BookingsViewModel(IsAdmin);

        if (IsAdmin)
        {
            Spots = new SpotsViewModel();
            Residents = new ResidentsViewModel();
            Report = new ReportViewModel();
        }
        else
        {
            Vehicles = new VehiclesViewModel();
            NewBooking = new NewBookingViewModel(Vehicles);
            NewBooking.BookingCreated += Bookings.Load;
        }
    }
}
