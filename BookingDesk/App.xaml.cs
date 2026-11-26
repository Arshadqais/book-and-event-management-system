using System.Diagnostics;
using System.IO;
using System.Windows;
using BookingDesk.Services;
using BookingDesk.ViewModels;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace BookingDesk;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try
        {
            var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BookingDesk");
            Directory.CreateDirectory(directory);
            var store = new BookingStore(Path.Combine(directory, "booking_system.db"));
            store.Initialize();
            MainWindow = new MainWindow { DataContext = new MainViewModel(store, new WindowsDialogs()) };
            MainWindow.Show();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or SqliteException or DbUpdateException)
        {
            Trace.TraceError("Database startup failed: {0}", error.GetType().Name);
            MessageBox.Show("Booking Desk could not open its local database. Check write access and free space in Local App Data, then try again.",
                "Booking Desk", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }
}
