using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using ParkingBooking.Helpers;
using ParkingBooking.ViewModels;

namespace ParkingBooking.Views;

public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();

        var vm = new LoginViewModel();
        vm.LoggedIn += user =>
        {
            Session.CurrentUser = user;
            new MainWindow().Show();
            Close();
        };
        DataContext = vm;
    }

    private void About_Click(object sender, RoutedEventArgs e) => AboutDialog.Show();
}
