using BookingDesk.Models;
using BookingDesk.Services;
using CommunityToolkit.Mvvm.ComponentModel;

namespace BookingDesk.ViewModels;

public sealed partial class DashboardViewModel(BookingStore store) : PageViewModel(store)
{
    [ObservableProperty] private int totalRooms;
    [ObservableProperty] private int availableRooms;
    [ObservableProperty] private int upcomingCount;
    [ObservableProperty] private int activeBookings;
    [ObservableProperty] private decimal totalRevenue;
    [ObservableProperty] private IReadOnlyList<Booking> todayBookings = [];
    [ObservableProperty] private IReadOnlyList<Event> upcomingEvents = [];

    protected override void Load()
    {
        var now = DateTime.Now;
        var rooms = Store.Rooms();
        var bookings = Store.Bookings();
        UpcomingEvents = Store.Events().Where(item => item.EventDate + item.EndTime > now).ToList();
        TodayBookings = bookings.Where(item => item.BookingDate == now.Date).ToList();
        TotalRooms = rooms.Count;
        AvailableRooms = rooms.Count(room => room.IsAvailable);
        UpcomingCount = UpcomingEvents.Count;
        ActiveBookings = bookings.Count(item =>
            (item.Status is BookingRules.Pending or BookingRules.Confirmed) && item.BookingDate + item.EndTime > now);
        TotalRevenue = bookings.Where(item => item.Status == BookingRules.Completed).Sum(item => item.TotalAmount);
    }
}
