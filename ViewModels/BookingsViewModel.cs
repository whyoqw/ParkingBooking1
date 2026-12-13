using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.ObjectModel;
using System.Windows.Input;
using ParkingBooking.Helpers;
using ParkingBooking.Models;
using ParkingBooking.Services;

namespace ParkingBooking.ViewModels;

/// <summary>Список бронирований: свои (жилец) или все (администратор).</summary>
public class BookingsViewModel : ObservableObject
{
    private readonly bool _isAdmin;
    private List<BookingInfo> _all = new();
    private string _search = "";
    private bool _showCancelled = true;
    private BookingInfo? _selected;

    public ObservableCollection<BookingInfo> Items { get; } = new();
    public BookingInfo? Selected { get => _selected; set => Set(ref _selected, value); }

    public string Search
    {
        get => _search;
        set { if (Set(ref _search, value)) ApplyFilter(); }
    }

    public bool ShowCancelled
    {
        get => _showCancelled;
        set { if (Set(ref _showCancelled, value)) ApplyFilter(); }
    }

    public ICommand RefreshCommand { get; }
    public ICommand CancelCommand { get; }

    public BookingsViewModel(bool isAdmin)
    {
        _isAdmin = isAdmin;
        RefreshCommand = new RelayCommand(_ => Load());
        CancelCommand = new RelayCommand(_ => Cancel());
        Load();
    }

    public void Load()
    {
        try
        {
            _all = ParkingService.GetBookings(_isAdmin ? null : Session.CurrentUser.UserId);
            ApplyFilter();
        }
        catch (Exception ex) { Dialogs.Error("Ошибка загрузки бронирований: " + ex.Message); }
    }

    private void ApplyFilter()
    {
        var q = Search.Trim();
        var list = _all.Where(b =>
            (ShowCancelled || b.Status != "Cancelled") &&
            (q.Length == 0 ||
             b.PlateNumber.Contains(q, StringComparison.CurrentCultureIgnoreCase) ||
             b.FullName.Contains(q, StringComparison.CurrentCultureIgnoreCase) ||
             b.ZoneName.Contains(q, StringComparison.CurrentCultureIgnoreCase) ||
             b.SpotNumber.Contains(q, StringComparison.CurrentCultureIgnoreCase) ||
             (b.Apartment ?? "").Contains(q, StringComparison.CurrentCultureIgnoreCase)));

        Items.Clear();
        foreach (var b in list) Items.Add(b);
    }

    private void Cancel()
    {
        if (Selected == null) { Dialogs.Error("Выберите бронирование в списке."); return; }
        if (!Selected.CanCancel) { Dialogs.Error("Это бронирование уже нельзя отменить (завершено или отменено)."); return; }
        if (!Dialogs.Confirm($"Отменить бронирование №{Selected.BookingId} ({Selected.ZoneName}, {Selected.SpotNumber})?")) return;

        try
        {
            if (!ParkingService.CancelBooking(Selected.BookingId, Session.CurrentUser.UserId, _isAdmin))
                Dialogs.Error("Не удалось отменить бронирование.");
            Load();
        }
        catch (Exception ex) { Dialogs.Error("Ошибка: " + ex.Message); }
    }
}
