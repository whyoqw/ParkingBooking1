using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.ObjectModel;
using System.Windows.Controls;
using System.Windows.Input;
using ParkingBooking.Helpers;
using ParkingBooking.Models;
using ParkingBooking.Services;

namespace ParkingBooking.ViewModels;

public class ResidentsViewModel : ObservableObject
{
    private User? _selected;
    private string _login = "", _fullName = "", _phone = "", _apartment = "";

    public ObservableCollection<User> Items { get; } = new();

    public User? Selected { get => _selected; set => Set(ref _selected, value); }
    public string Login { get => _login; set => Set(ref _login, value); }
    public string FullName { get => _fullName; set => Set(ref _fullName, value); }
    public string Phone { get => _phone; set => Set(ref _phone, value); }
    public string Apartment { get => _apartment; set => Set(ref _apartment, value); }

    public ICommand AddCommand { get; }
    public ICommand ToggleActiveCommand { get; }
    public ICommand RefreshCommand { get; }

    public ResidentsViewModel()
    {
        AddCommand = new RelayCommand(p => Add(p as PasswordBox));
        ToggleActiveCommand = new RelayCommand(_ => ToggleActive());
        RefreshCommand = new RelayCommand(_ => Load());
        Load();
    }

    public void Load()
    {
        try
        {
            Items.Clear();
            foreach (var u in UserService.GetResidents()) Items.Add(u);
        }
        catch (Exception ex) { Dialogs.Error("Ошибка загрузки жильцов: " + ex.Message); }
    }

    private void Add(PasswordBox? pwd)
    {
        var password = pwd?.Password ?? "";
        if (string.IsNullOrWhiteSpace(Login) || string.IsNullOrWhiteSpace(FullName) || string.IsNullOrWhiteSpace(Apartment))
        {
            Dialogs.Error("Укажите логин, ФИО и номер квартиры.");
            return;
        }
        if (password.Length < 4) { Dialogs.Error("Пароль должен содержать не менее 4 символов."); return; }

        try
        {
            UserService.AddResident(Login.Trim(), password, FullName.Trim(), Phone.Trim(), Apartment.Trim());
            Login = FullName = Phone = Apartment = "";
            pwd?.Clear();
            Load();
        }
        catch (InvalidOperationException ex) { Dialogs.Error(ex.Message); }
        catch (Exception ex) { Dialogs.Error("Ошибка: " + ex.Message); }
    }

    private void ToggleActive()
    {
        if (Selected == null) { Dialogs.Error("Выберите жильца в списке."); return; }
        try
        {
            UserService.SetActive(Selected.UserId, !Selected.IsActive);
            Load();
        }
        catch (Exception ex) { Dialogs.Error("Ошибка: " + ex.Message); }
    }
}
