using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using ParkingBooking.Services;

namespace ParkingBooking;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        try
        {
            DbInit.EnsureCreated();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "Не удалось подключиться к базе данных SQL Server.\n\n" +
                "Проверьте, что установлен SQL Server (или LocalDB) и верна строка подключения в файле appsettings.json.\n\n" +
                "Строка подключения: " + Db.ConnectionString + "\n\nОшибка: " + ex.Message,
                "Бронирование парковочных мест", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
            return;
        }
        base.OnStartup(e);
    }
}
