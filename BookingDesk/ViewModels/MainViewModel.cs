using BookingDesk.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace BookingDesk.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{
    private readonly Dictionary<string, PageViewModel> pages;

    [ObservableProperty] private PageViewModel currentPage;
    [ObservableProperty] private string section = "Dashboard";

    public string AccountLabel { get; }
    private readonly Action signOut;

    [RelayCommand]
    private void SignOut() => signOut();

    public MainViewModel(BookingStore store, IUserDialogs dialogs, UserSession session, Action signOut)
    {
        this.signOut = signOut;
        AccountLabel = $"{session.Username} · {session.Role}";
        var bookings = new BookingsViewModel(store);
        pages = new()
        {
            ["Dashboard"] = new DashboardViewModel(store),
            ["Rooms"] = new RoomsViewModel(store, dialogs),
            ["Events"] = new EventsViewModel(store, dialogs, item =>
            {
                Navigate("Bookings");
                bookings.NewForEvent(item);
            }),
            ["Bookings"] = bookings
        };
        currentPage = pages[Section];
        currentPage.Refresh();
    }

    [RelayCommand]
    private void Navigate(string section)
    {
        if (!pages.TryGetValue(section, out var page))
            return;
        Section = section;
        CurrentPage = page;
        page.Refresh();
    }
}
