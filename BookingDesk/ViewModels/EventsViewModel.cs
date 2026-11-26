using BookingDesk.Models;
using BookingDesk.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace BookingDesk.ViewModels;

public sealed partial class EventsViewModel(BookingStore store, IUserDialogs dialogs, Action<Event> bookEvent) : PageViewModel(store)
{
    private int editingId;

    [ObservableProperty] private IReadOnlyList<Event> rows = [];
    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(EditCommand)), NotifyCanExecuteChangedFor(nameof(DeleteCommand)),
     NotifyCanExecuteChangedFor(nameof(BookRoomCommand))]
    private Event? selected;
    [ObservableProperty] private string editorTitle = "New event";
    [ObservableProperty] private string title = "";
    [ObservableProperty] private string description = "";
    [ObservableProperty] private string organizerName = "";
    [ObservableProperty] private string organizerContact = "";
    [ObservableProperty] private DateTime? eventDate = DateTime.Today;
    [ObservableProperty] private string startTime = "09:00";
    [ObservableProperty] private string endTime = "10:00";
    [ObservableProperty] private string guests = "";

    protected override void Load() => Rows = Store.Events();

    private bool CanManageSelection() => IsAdmin && HasSelection();

    private bool HasSelection() => Selected is not null;

    [RelayCommand]
    private void New() => Fill(new Event());

    [RelayCommand(CanExecute = nameof(CanManageSelection))]
    private void Edit()
    {
        if (Selected is { } item)
            Fill(item);
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void BookRoom()
    {
        if (Selected is { } item)
            bookEvent(item);
    }

    [RelayCommand(CanExecute = nameof(CanManageSelection))]
    private void Delete()
    {
        if (Selected is not { } item || !dialogs.Confirm($"Delete “{item.Title}”? Linked bookings will become standalone."))
            return;
        Perform(() =>
        {
            Store.DeleteEvent(item.Id);
            if (editingId == item.Id)
                New();
            Load();
        }, "Event deleted.");
    }

    [RelayCommand]
    private void Save() => Perform(() =>
    {
        if (EventDate is not { } date || !BookingRules.TryTime(StartTime, out var start) ||
            !BookingRules.TryTime(EndTime, out var end) || !int.TryParse(Guests, out var guestCount))
            throw new BookingException("Enter a date, start and end times in HH:mm, and a whole-number guest count.");
        Store.SaveEvent(new Event
        {
            Id = editingId, Title = Title, Description = Description, OrganizerName = OrganizerName,
            OrganizerContact = OrganizerContact, EventDate = date, StartTime = start, EndTime = end, ExpectedGuests = guestCount
        });
        New();
        Load();
    }, "Event saved.");

    private void Fill(Event item)
    {
        editingId = item.Id;
        EditorTitle = editingId == 0 ? "New event" : "Edit event";
        Title = item.Title;
        Description = item.Description;
        OrganizerName = item.OrganizerName;
        OrganizerContact = item.OrganizerContact;
        EventDate = item.EventDate;
        StartTime = BookingRules.FormatTime(item.StartTime);
        EndTime = BookingRules.FormatTime(item.EndTime);
        Guests = editingId == 0 ? "" : item.ExpectedGuests.ToString();
    }
}
