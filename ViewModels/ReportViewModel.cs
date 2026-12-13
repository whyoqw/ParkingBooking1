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

public class ReportViewModel : ObservableObject
{
    private DateTime? _from = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
    private DateTime? _to = DateTime.Today;
    private string _total = "";

    public ObservableCollection<ZoneReportRow> Rows { get; } = new();

    public DateTime? From { get => _from; set => Set(ref _from, value); }
    public DateTime? To { get => _to; set => Set(ref _to, value); }
    public string Total { get => _total; set => Set(ref _total, value); }

    public ICommand BuildCommand { get; }

    public ReportViewModel()
    {
        BuildCommand = new RelayCommand(_ => Build());
    }

    private void Build()
    {
        if (From == null || To == null) { Dialogs.Error("Укажите период отчёта."); return; }
        if (To < From) { Dialogs.Error("Дата окончания не может быть раньше даты начала."); return; }

        try
        {
            var rows = ParkingService.GetZoneReport(From.Value.Date, To.Value.Date.AddDays(1));
            Rows.Clear();
            foreach (var r in rows) Rows.Add(r);
            Total = $"Итого: бронирований — {rows.Sum(r => r.BookingsCount)}, " +
                    $"часов — {rows.Sum(r => r.HoursBooked):N1}, " +
                    $"выручка — {rows.Sum(r => r.Revenue):N2} ₽";
        }
        catch (Exception ex) { Dialogs.Error("Ошибка построения отчёта: " + ex.Message); }
    }
}
