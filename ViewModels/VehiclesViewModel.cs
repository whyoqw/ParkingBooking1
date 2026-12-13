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

public class VehiclesViewModel : ObservableObject
{
    private Vehicle? _selected;
    private string _plate = "", _brand = "", _model = "", _color = "";

    public ObservableCollection<Vehicle> Items { get; } = new();

    public Vehicle? Selected { get => _selected; set => Set(ref _selected, value); }
    public string Plate { get => _plate; set => Set(ref _plate, value); }
    public string Brand { get => _brand; set => Set(ref _brand, value); }
    public string Model { get => _model; set => Set(ref _model, value); }
    public string Color { get => _color; set => Set(ref _color, value); }

    public ICommand AddCommand { get; }
    public ICommand DeleteCommand { get; }

    public VehiclesViewModel()
    {
        AddCommand = new RelayCommand(_ => Add());
        DeleteCommand = new RelayCommand(_ => Delete());
        Load();
    }

    public void Load()
    {
        try
        {
            Items.Clear();
            foreach (var v in VehicleService.GetByUser(Session.CurrentUser.UserId)) Items.Add(v);
        }
        catch (Exception ex) { Dialogs.Error("Ошибка загрузки автомобилей: " + ex.Message); }
    }

    private void Add()
    {
        if (string.IsNullOrWhiteSpace(Plate) || string.IsNullOrWhiteSpace(Brand) || string.IsNullOrWhiteSpace(Model))
        {
            Dialogs.Error("Укажите госномер, марку и модель.");
            return;
        }

        try
        {
            VehicleService.Add(Session.CurrentUser.UserId, Plate, Brand, Model, Color);
            Plate = Brand = Model = Color = "";
            Load();
        }
        catch (InvalidOperationException ex) { Dialogs.Error(ex.Message); }
        catch (Exception ex) { Dialogs.Error("Ошибка: " + ex.Message); }
    }

    private void Delete()
    {
        if (Selected == null) { Dialogs.Error("Выберите автомобиль в списке."); return; }
        if (!Dialogs.Confirm($"Удалить автомобиль {Selected.PlateNumber}?")) return;

        try
        {
            VehicleService.Delete(Selected.VehicleId, Session.CurrentUser.UserId);
            Load();
        }
        catch (InvalidOperationException ex) { Dialogs.Error(ex.Message); }
        catch (Exception ex) { Dialogs.Error("Ошибка: " + ex.Message); }
    }
}
