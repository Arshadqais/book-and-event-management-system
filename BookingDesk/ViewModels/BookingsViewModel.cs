using BookingDesk.Models;
using BookingDesk.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace BookingDesk.ViewModels;

public sealed partial class BookingsViewModel(BookingStore store) : PageViewModel(store)
{
    private List<Booking> allBookings = [];
    private List<Room> allRooms = [];
    private Booking? editing;

    public sealed record EventChoice(int? Id, string Label);
    public IReadOnlyList<string> Statuses => BookingRules.Statuses;
    public IReadOnlyList<string> StatusFilters { get; } = ["All statuses", .. BookingRules.Statuses];

    [ObservableProperty] private IReadOnlyList<Booking> rows = [];
    [ObservableProperty] private IReadOnlyList<Room> rooms = [];
    [ObservableProperty] private IReadOnlyList<EventChoice> events = [];
    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(EditCommand)), NotifyCanExecuteChangedFor(nameof(ChangeStatusCommand))]
    private Booking? selected;
    [ObservableProperty] private string statusFilter = "All statuses";
    [ObservableProperty] private DateTime? dateFilter;
    [ObservableProperty] private string editorTitle = "New booking";
    [ObservableProperty] private Room? selectedRoom;
    [ObservableProperty] private EventChoice? selectedEvent;
    [ObservableProperty] private string customerName = "";
    [ObservableProperty] private string customerPhone = "";
    [ObservableProperty] private DateTime? bookingDate = DateTime.Today;
    [ObservableProperty] private string startTime = "09:00";
    [ObservableProperty] private string endTime = "10:00";
    [ObservableProperty] private string status = BookingRules.Pending;
    [ObservableProperty] private decimal? totalAmount;

    protected override void Load()
    {
        var roomId = SelectedRoom?.Id;
        var eventId = SelectedEvent?.Id;
        allRooms = Store.Rooms();
        Rooms = allRooms.Where(room => room.IsAvailable || room.Id == editing?.RoomId).ToList();
        Events = [new(null, "No linked event"), .. Store.Events().Select(item =>
            new EventChoice(item.Id, $"{item.Title} · {item.EventDate:d}"))];
        SelectedRoom = Rooms.FirstOrDefault(room => room.Id == roomId);
        SelectedEvent = Events.FirstOrDefault(item => item.Id == eventId) ?? Events[0];
        allBookings = Store.Bookings();
        ApplyFilters();
    }

    partial void OnStatusFilterChanged(string value) => ApplyFilters();
    partial void OnDateFilterChanged(DateTime? value) => ApplyFilters();
    partial void OnSelectedRoomChanged(Room? value) => CalculateTotal();
    partial void OnBookingDateChanged(DateTime? value) => CalculateTotal();
    partial void OnStartTimeChanged(string value) => CalculateTotal();
    partial void OnEndTimeChanged(string value) => CalculateTotal();

    private void ApplyFilters() => Rows = allBookings.Where(item =>
        (StatusFilter == "All statuses" || item.Status == StatusFilter) &&
        (DateFilter is null || item.BookingDate == DateFilter.Value.Date)).ToList();

    private void CalculateTotal()
    {
        TotalAmount = null;
        if (SelectedRoom is not { } room || !BookingRules.TryTime(StartTime, out var start) ||
            !BookingRules.TryTime(EndTime, out var end) || !BookingRules.ValidRange(start, end))
            return;
        TotalAmount = editing is { } old && room.Id == old.RoomId && BookingDate == old.BookingDate &&
            start == old.StartTime && end == old.EndTime
            ? old.TotalAmount
            : BookingRules.Amount(room.HourlyRate, start, end);
    }

    public void NewForEvent(Event item)
    {
        Fill(null);
        SelectedEvent = Events.FirstOrDefault(choice => choice.Id == item.Id);
        CustomerName = item.OrganizerName;
        BookingDate = item.EventDate;
        StartTime = BookingRules.FormatTime(item.StartTime);
        EndTime = BookingRules.FormatTime(item.EndTime);
    }

    private bool HasSelection() => IsAdmin && Selected is not null;

    [RelayCommand]
    private void ClearDate() => DateFilter = null;

    [RelayCommand]
    private void New() => Fill(null);

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void Edit()
    {
        if (Selected is { } item)
            Fill(item);
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void ChangeStatus(string target)
    {
        if (Selected is not { } item)
            return;
        Perform(() =>
        {
            Store.SetBookingStatus(item.Id, target);
            if (editing?.Id == item.Id)
                Status = target;
            Load();
        }, $"Booking marked {target.ToLowerInvariant()}.");
    }

    [RelayCommand]
    private void Save() => Perform(() =>
    {
        if (SelectedRoom is not { } room || BookingDate is not { } date || !BookingRules.TryTime(StartTime, out var start) ||
            !BookingRules.TryTime(EndTime, out var end))
            throw new BookingException("Choose a room and date, and enter start and end times in HH:mm.");
        Store.SaveBooking(new Booking
        {
            Id = editing?.Id ?? 0, CustomerName = CustomerName, CustomerPhone = CustomerPhone,
            RoomId = room.Id, EventId = SelectedEvent?.Id, BookingDate = date, StartTime = start, EndTime = end, Status = Status
        });
        Fill(null);
        Load();
    }, "Booking saved.");

    private void Fill(Booking? item)
    {
        editing = item;
        EditorTitle = item is null ? "New booking" : "Edit booking";
        Rooms = allRooms.Where(room => room.IsAvailable || room.Id == item?.RoomId).ToList();
        SelectedRoom = Rooms.FirstOrDefault(room => room.Id == item?.RoomId);
        SelectedEvent = Events.FirstOrDefault(choice => choice.Id == item?.EventId);
        CustomerName = item?.CustomerName ?? "";
        CustomerPhone = item?.CustomerPhone ?? "";
        BookingDate = item?.BookingDate ?? DateTime.Today;
        StartTime = item is null ? "09:00" : BookingRules.FormatTime(item.StartTime);
        EndTime = item is null ? "10:00" : BookingRules.FormatTime(item.EndTime);
        Status = item?.Status ?? BookingRules.Pending;
        CalculateTotal();
    }
}
