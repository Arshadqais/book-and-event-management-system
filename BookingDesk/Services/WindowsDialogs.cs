using System.Windows;

namespace BookingDesk.Services;

public sealed class WindowsDialogs : IUserDialogs
{
    public bool Confirm(string message) =>
        MessageBox.Show(Application.Current.MainWindow, message, "Booking Desk", MessageBoxButton.YesNo,
            MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;
}
