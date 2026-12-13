using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows.Input;
using ParkingBooking.Helpers;
using ParkingBooking.Models;
using ParkingBooking.Services;

namespace ParkingBooking.ViewModels;

public class LoginViewModel : ObservableObject
{
    private string _login = "";
    private string _error = "";

    public event Action<User>? LoggedIn;

    public string Login { get => _login; set => Set(ref _login, value); }
    public string Error { get => _error; set => Set(ref _error, value); }

    public ICommand LoginCommand { get; }

    public LoginViewModel()
    {
        LoginCommand = new RelayCommand(p =>
        {
            var password = (p as PasswordBox)?.Password ?? "";
            Error = "";
            if (string.IsNullOrWhiteSpace(Login) || password.Length == 0)
            {
                Error = "Введите логин и пароль";
                return;
            }

            try
            {
                var user = UserService.Authenticate(Login.Trim(), password);
                if (user == null) { Error = "Неверный логин или пароль"; return; }
                if (!user.IsActive) { Error = "Учётная запись заблокирована"; return; }
                LoggedIn?.Invoke(user);
            }
            catch (Exception ex)
            {
                Error = "Не удалось подключиться к базе данных: " + ex.Message;
            }
        });
    }
}
