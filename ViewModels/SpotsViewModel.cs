using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using ParkingBooking.Helpers;
using ParkingBooking.Models;
using ParkingBooking.Services;

namespace ParkingBooking.ViewModels;

public class SpotsViewModel : ObservableObject
{
    private Spot? _selected;
    private Zone? _zone;
    private string _number = "", _type = "Standard", _price = "50";
    private string _newZoneName = "", _newZoneDescription = "";

    public ObservableCollection<Spot> Spots { get; } = new();
    public ObservableCollection<Zone> Zones { get; } = new();
    public Option[] Types => Spot.Types;

    public Spot? Selected { get => _selected; set => Set(ref _selected, value); }
    public Zone? SelectedZone { get => _zone; set => Set(ref _zone, value); }
    public string Number { get => _number; set => Set(ref _number, value); }
    public string SelectedType { get => _type; set => Set(ref _type, value); }
    public string PriceText { get => _price; set => Set(ref _price, value); }
    public string NewZoneName { get => _newZoneName; set => Set(ref _newZoneName, value); }
    public string NewZoneDescription { get => _newZoneDescription; set => Set(ref _newZoneDescription, value); }

    public ICommand AddSpotCommand { get; }
    public ICommand ToggleActiveCommand { get; }
    public ICommand SetPriceCommand { get; }
    public ICommand AddZoneCommand { get; }
    public ICommand RefreshCommand { get; }

    public SpotsViewModel()
    {
        AddSpotCommand = new RelayCommand(_ => AddSpot());
        ToggleActiveCommand = new RelayCommand(_ => ToggleActive());
        SetPriceCommand = new RelayCommand(_ => SetPrice());
        AddZoneCommand = new RelayCommand(_ => AddZone());
        RefreshCommand = new RelayCommand(_ => Load());
        Load();
    }

    public void Load()
    {
        try
        {
            var selectedZoneId = SelectedZone?.ZoneId;
            Zones.Clear();
            foreach (var z in ParkingService.GetZones()) Zones.Add(z);
            SelectedZone = Zones.FirstOrDefault(z => z.ZoneId == selectedZoneId) ?? Zones.FirstOrDefault();

            Spots.Clear();
            foreach (var s in ParkingService.GetSpots()) Spots.Add(s);
        }
        catch (Exception ex) { Dialogs.Error("Ошибка загрузки данных: " + ex.Message); }
    }

    private bool TryParsePrice(out decimal price)
    {
        if (decimal.TryParse(PriceText.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out price) && price >= 0)
            return true;
        Dialogs.Error("Цена должна быть неотрицательным числом.");
        return false;
    }

    private void AddSpot()
    {
        if (SelectedZone == null) { Dialogs.Error("Выберите зону."); return; }
        if (string.IsNullOrWhiteSpace(Number)) { Dialogs.Error("Укажите номер места."); return; }
        if (!TryParsePrice(out var price)) return;

        try
        {
            ParkingService.AddSpot(SelectedZone.ZoneId, Number, SelectedType, price);
            Number = "";
            Load();
        }
        catch (InvalidOperationException ex) { Dialogs.Error(ex.Message); }
        catch (Exception ex) { Dialogs.Error("Ошибка: " + ex.Message); }
    }

    private void ToggleActive()
    {
        if (Selected == null) { Dialogs.Error("Выберите место в списке."); return; }
        try
        {
            ParkingService.SetSpotActive(Selected.SpotId, !Selected.IsActive);
            Load();
        }
        catch (Exception ex) { Dialogs.Error("Ошибка: " + ex.Message); }
    }

    private void SetPrice()
    {
        if (Selected == null) { Dialogs.Error("Выберите место в списке."); return; }
        if (!TryParsePrice(out var price)) return;
        try
        {
            ParkingService.SetSpotPrice(Selected.SpotId, price);
            Load();
        }
        catch (Exception ex) { Dialogs.Error("Ошибка: " + ex.Message); }
    }

    private void AddZone()
    {
        if (string.IsNullOrWhiteSpace(NewZoneName)) { Dialogs.Error("Укажите название зоны."); return; }
        try
        {
            ParkingService.AddZone(NewZoneName, NewZoneDescription);
            NewZoneName = NewZoneDescription = "";
            Load();
        }
        catch (InvalidOperationException ex) { Dialogs.Error(ex.Message); }
        catch (Exception ex) { Dialogs.Error("Ошибка: " + ex.Message); }
    }
}
