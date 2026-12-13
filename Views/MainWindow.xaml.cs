using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace ParkingBooking.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            // скрытая вкладка не должна оставаться выбранной
            Tabs.SelectedItem = Tabs.Items.OfType<System.Windows.Controls.TabItem>()
                .FirstOrDefault(t => t.Visibility == Visibility.Visible);
        };
    }

    private void About_Click(object sender, RoutedEventArgs e) => ParkingBooking.Helpers.AboutDialog.Show();

    private void Logout_Click(object sender, RoutedEventArgs e)
    {
        new LoginWindow().Show();
        Close();
    }
}
