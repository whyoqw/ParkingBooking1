using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.ObjectModel;
using System.Windows.Input;
using Microsoft.Data.SqlClient;
using ParkingBooking.Helpers;
using ParkingBooking.Models;
using ParkingBooking.Services;

namespace ParkingBooking.ViewModels;

public class NewBookingViewModel : ObservableObject
{
    private readonly VehiclesViewModel _vehiclesVm;
    private Zone? _selectedZone;
    private Vehicle? _selectedVehicle;
    private Spot? _selectedSpot;
    private DateTime? _startDate, _endDate;
    private string _startTime = "", _endTime = "";
    private string _estimate = "", _message = "";

    public event Action? BookingCreated;

    public ObservableCollection<Vehicle> Vehicles => _vehiclesVm.Items;
    public ObservableCollection<Zone> Zones { get; } = new();
    public ObservableCollection<Spot> FreeSpots { get; } = new();

    public Vehicle? SelectedVehicle { get => _selectedVehicle; set => Set(ref _selectedVehicle, value); }
    public Zone? SelectedZone { get => _selectedZone; set => Set(ref _selectedZone, value); }
    public Spot? SelectedSpot
    {
        get => _selectedSpot;
        set { if (Set(ref _selectedSpot, value)) UpdateEstimate(); }
    }

    public DateTime? StartDate { get => _startDate; set => Set(ref _startDate, value); }
    public DateTime? EndDate { get => _endDate; set => Set(ref _endDate, value); }
    public string StartTimeText { get => _startTime; set => Set(ref _startTime, value); }
    public string EndTimeText { get => _endTime; set => Set(ref _endTime, value); }
    public string Estimate { get => _estimate; set => Set(ref _estimate, value); }
    public string Message { get => _message; set => Set(ref _message, value); }

    public ICommand FindCommand { get; }
    public ICommand BookCommand { get; }

    public NewBookingViewModel(VehiclesViewModel vehicles)
    {
        _vehiclesVm = vehicles;

        FindCommand = new RelayCommand(_ => Find());
        BookCommand = new RelayCommand(_ => Book());

        try
        {
            Zones.Add(new Zone { ZoneId = 0, Name = "Все зоны" });
            foreach (var z in ParkingService.GetZones()) Zones.Add(z);
        }
        catch (Exception ex) { Dialogs.Error("Ошибка загрузки зон: " + ex.Message); }

        SelectedZone = Zones.FirstOrDefault();
        SelectedVehicle = Vehicles.FirstOrDefault();
        Vehicles.CollectionChanged += (_, _) =>
        {
            if (SelectedVehicle == null || !Vehicles.Contains(SelectedVehicle))
                SelectedVehicle = Vehicles.FirstOrDefault();
        };

        var start = DateTime.Now.Date.AddHours(DateTime.Now.Hour + 1);
        var end = start.AddHours(2);
        StartDate = start.Date;
        StartTimeText = start.ToString("HH:mm");
        EndDate = end.Date;
        EndTimeText = end.ToString("HH:mm");
    }

    private bool TryGetRange(out DateTime start, out DateTime end, out string error)
    {
        start = end = default;
        error = "";

        if (StartDate == null || EndDate == null) { error = "Укажите даты начала и окончания."; return false; }
        if (!TimeSpan.TryParse(StartTimeText, out var ts) || ts < TimeSpan.Zero || ts >= TimeSpan.FromDays(1) ||
            !TimeSpan.TryParse(EndTimeText, out var te) || te < TimeSpan.Zero || te >= TimeSpan.FromDays(1))
        { error = "Время вводится в формате ЧЧ:ММ, например 18:30."; return false; }

        start = StartDate.Value.Date + ts;
        end = EndDate.Value.Date + te;

        if (end <= start) { error = "Время окончания должно быть позже времени начала."; return false; }
        if (start < DateTime.Now.AddMinutes(-5)) { error = "Нельзя бронировать на прошедшее время."; return false; }
        if (end > start.AddDays(30)) { error = "Максимальный срок бронирования — 30 суток."; return false; }
        return true;
    }

    private void Find()
    {
        Message = "";
        if (!TryGetRange(out var start, out var end, out var error)) { Message = error; return; }

        try
        {
            FreeSpots.Clear();
            int? zoneId = SelectedZone is { ZoneId: > 0 } ? SelectedZone.ZoneId : null;
            foreach (var s in ParkingService.GetFreeSpots(start, end, zoneId)) FreeSpots.Add(s);
            Message = FreeSpots.Count > 0 ? $"Свободных мест: {FreeSpots.Count}" : "Свободных мест на это время нет.";
            UpdateEstimate();
        }
        catch (Exception ex) { Message = "Ошибка: " + ex.Message; }
    }

    private void UpdateEstimate()
    {
        if (SelectedSpot == null || !TryGetRange(out var start, out var end, out _)) { Estimate = ""; return; }
        var hours = Math.Ceiling((end - start).TotalMinutes / 60.0);
        Estimate = $"Стоимость: {(decimal)hours * SelectedSpot.PricePerHour:N2} ₽ ({hours} ч)";
    }

    private void Book()
    {
        if (SelectedVehicle == null) { Dialogs.Error("Выберите автомобиль (если список пуст — добавьте его во вкладке «Мои автомобили»)."); return; }
        if (SelectedSpot == null) { Dialogs.Error("Сначала найдите свободные места и выберите одно из них."); return; }
        if (!TryGetRange(out var start, out var end, out var error)) { Dialogs.Error(error); return; }

        var text = $"Забронировать место {SelectedSpot.SpotNumber} ({SelectedSpot.ZoneName})\n" +
                   $"с {start:dd.MM.yyyy HH:mm} по {end:dd.MM.yyyy HH:mm}?\n{Estimate}";
        if (!Dialogs.Confirm(text)) return;

        try
        {
            ParkingService.CreateBooking(Session.CurrentUser.UserId, SelectedVehicle.VehicleId,
                                         SelectedSpot.SpotId, start, end);
            Dialogs.Info("Бронирование создано.");
            BookingCreated?.Invoke();
            Find();
        }
        catch (SqlException ex) when (ex.Number >= 50000)
        {
            Dialogs.Error(ex.Message);
            Find();
        }
        catch (Exception ex) { Dialogs.Error("Не удалось создать бронирование: " + ex.Message); }
    }
}
