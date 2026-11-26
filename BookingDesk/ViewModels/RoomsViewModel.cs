using System.Globalization;
using BookingDesk.Models;
using BookingDesk.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace BookingDesk.ViewModels;

public sealed partial class RoomsViewModel(BookingStore store, IUserDialogs dialogs) : PageViewModel(store)
{
    private List<Room> allRooms = [];
    private int editingId;

    public IReadOnlyList<string> RoomTypes => BookingRules.RoomTypes;
    public IReadOnlyList<string> TypeFilters { get; } = ["All types", .. BookingRules.RoomTypes];
    public IReadOnlyList<string> AvailabilityFilters { get; } = ["All availability", "Available", "Unavailable"];

    [ObservableProperty] private IReadOnlyList<Room> rows = [];
    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(EditCommand)), NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
    private Room? selected;
    [ObservableProperty] private string search = "";
    [ObservableProperty] private string typeFilter = "All types";
    [ObservableProperty] private string availabilityFilter = "All availability";
    [ObservableProperty] private string editorTitle = "New room";
    [ObservableProperty] private string roomNumber = "";
    [ObservableProperty] private string roomName = "";
    [ObservableProperty] private string roomType = "Conference";
    [ObservableProperty] private string capacity = "";
    [ObservableProperty] private string hourlyRate = "";
    [ObservableProperty] private bool isAvailable = true;

    protected override void Load()
    {
        allRooms = Store.Rooms();
        ApplyFilters();
    }

    partial void OnSearchChanged(string value) => ApplyFilters();
    partial void OnTypeFilterChanged(string value) => ApplyFilters();
    partial void OnAvailabilityFilterChanged(string value) => ApplyFilters();

    private void ApplyFilters()
    {
        var term = Search.Trim();
        Rows = allRooms.Where(room =>
            (TypeFilter == "All types" || room.Type == TypeFilter) &&
            (AvailabilityFilter == "All availability" || room.IsAvailable == (AvailabilityFilter == "Available")) &&
            (room.RoomNumber.Contains(term, StringComparison.CurrentCultureIgnoreCase) ||
             room.Name.Contains(term, StringComparison.CurrentCultureIgnoreCase))).ToList();
    }

    private bool HasSelection() => IsAdmin && Selected is not null;

    [RelayCommand]
    private void New() => Fill(new Room());

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void Edit()
    {
        if (Selected is { } room)
            Fill(room);
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void Delete()
    {
        if (Selected is not { } room || !dialogs.Confirm($"Delete {room.DisplayName}?"))
            return;
        Perform(() =>
        {
            Store.DeleteRoom(room.Id);
            if (editingId == room.Id)
                New();
            Load();
        }, "Room deleted.");
    }

    [RelayCommand]
    private void Save() => Perform(() =>
    {
        if (!int.TryParse(Capacity, out var people) || !decimal.TryParse(HourlyRate, out var rate))
            throw new BookingException("Enter a whole-number capacity and a valid hourly rate.");
        Store.SaveRoom(new Room
        {
            Id = editingId, RoomNumber = RoomNumber, Name = RoomName, Type = RoomType,
            Capacity = people, HourlyRate = rate, IsAvailable = IsAvailable
        });
        New();
        Load();
    }, "Room saved.");

    private void Fill(Room room)
    {
        editingId = room.Id;
        EditorTitle = editingId == 0 ? "New room" : "Edit room";
        RoomNumber = room.RoomNumber;
        RoomName = room.Name;
        RoomType = room.Type;
        Capacity = editingId == 0 ? "" : room.Capacity.ToString(CultureInfo.CurrentCulture);
        HourlyRate = editingId == 0 ? "" : room.HourlyRate.ToString("0.00", CultureInfo.CurrentCulture);
        IsAvailable = room.IsAvailable;
    }
}
