using System.Windows;

namespace ParkingBooking.Helpers;

/// <summary>Окно «О программе».</summary>
public static class AboutDialog
{
    public static void Show()
    {
        MessageBox.Show(
            "Бронирование парковочных мест в жилом комплексе\n" +
            "Курсовой проект по МДК.01.01 «Разработка программных модулей»\n\n" +
            "Разработчик: Галимзянов Богдан Рэстемович\n" +
            "Группа: Ип3-24\n" +
            "Колледж: ЧЭМК, г. Чебоксары\n" +
            "Год: 2026\n\n" +
            "Технологии: C#, .NET 8, WPF (MVVM), Microsoft SQL Server",
            "О программе", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}
