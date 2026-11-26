using BookingDesk.Models;
using BookingDesk.Services;
using BookingDesk.ViewModels;
using Microsoft.Data.Sqlite;

var directory = Directory.CreateTempSubdirectory("booking-desk-");
try
{
    var path = Path.Combine(directory.FullName, "booking_system.db");
    var store = new BookingStore(path, UserRole.Admin);
    store.Initialize();
    store.Initialize();
    Check("First launch seeds exactly once", () => store.Rooms().Count == 4 &&
        store.Events().Count == 1 && store.Bookings().Count == 2);
    var accounts = new AccountStore(path);
    Check("Existing booking databases support first-time account setup", accounts.NeedsSetup);
    const string adminPassword = "Test admin passphrase";
    const string employeePassword = "Test employee passphrase";
    accounts.SetUp(adminPassword, employeePassword);
    var admin = accounts.SignIn(" ADMIN ", adminPassword) ?? throw new InvalidOperationException("Admin sign-in failed.");
    var employee = accounts.SignIn("employee", employeePassword) ?? throw new InvalidOperationException("Employee sign-in failed.");
    Check("Credentials map to separate roles and survive reopening", () => admin.Role == UserRole.Admin &&
        employee.Role == UserRole.Employee && !new AccountStore(path).NeedsSetup());
    Check("Incorrect credentials fail", () => accounts.SignIn("admin", employeePassword) is null);
    Reject("Setup cannot replace existing accounts", () => accounts.SetUp(adminPassword, employeePassword), "already exist");
    var employeeStore = new BookingStore(path, employee.Role);
    Reject("Employees cannot change rooms", () => employeeStore.SaveRoom(new Room()), "requires an admin");
    Reject("Employees cannot change events", () => employeeStore.SaveEvent(new Event()), "requires an admin");
    var room = new Room { RoomNumber = "smoke", Name = "Smoke test room", Type = "Meeting", Capacity = 10, HourlyRate = 75 };
    store.SaveRoom(room);
    Reject("Duplicate room number is case-insensitive", () => store.SaveRoom(new Room
    {
        RoomNumber = "SMOKE", Name = "Duplicate", Type = "Meeting", Capacity = 10
    }), "already in use");
    var date = DateTime.Today.AddDays(10);
    Booking Slot(int start, double end) => new()
    {
        RoomId = room.Id, BookingDate = date, StartTime = TimeSpan.FromHours(start),
        EndTime = TimeSpan.FromHours(end), CustomerName = "Test customer", CustomerPhone = "555-0100"
    };

    var employeeBooking = Slot(20, 21);
    employeeStore.SaveBooking(employeeBooking);
    Check("Employees can create pending bookings", () => employeeBooking.Id > 0);
    Reject("Employees cannot edit booked records", () => employeeStore.SaveBooking(employeeBooking), "Employees can create pending");
    Reject("Employees cannot confirm bookings", () => employeeStore.SetBookingStatus(employeeBooking.Id, BookingRules.Confirmed), "requires an admin");
    var first = Slot(9, 10.5);
    store.SaveBooking(first);
    Check("Fractional hours calculate a stored amount", () => first.TotalAmount == 112.50m &&
        new BookingStore(path, UserRole.Admin).Bookings().Single(item => item.Id == first.Id).TotalAmount == 112.50m);
    Reject("Overlapping room slot is rejected", () => store.SaveBooking(Slot(10, 11)), "already has a booking");
    Reject("Invalid range is rejected", () => store.SaveBooking(Slot(12, 12)), "time range");
    var adjacent = Slot(10, 11);
    adjacent.StartTime = first.EndTime;
    store.SaveBooking(adjacent);
    Check("Adjacent booking is allowed", () => adjacent.Id > 0);

    store.SetBookingStatus(first.Id, BookingRules.Cancelled);
    var replacement = Slot(9, 10);
    store.SaveBooking(replacement);
    Reject("Cancelled bookings release the slot and cannot be restored into a conflict",
        () => store.SetBookingStatus(first.Id, BookingRules.Confirmed), "already has a booking");

    room.HourlyRate = 100;
    store.SaveRoom(room);
    store.SetBookingStatus(replacement.Id, BookingRules.Completed);
    Check("Completed revenue preserves the original booking price", () =>
    {
        var dashboard = new DashboardViewModel(store);
        dashboard.Refresh();
        return dashboard.TotalRevenue == 75m;
    });

    var item = new Event
    {
        Title = "Smoke event", OrganizerName = "Test organizer", OrganizerContact = "555-0110",
        EventDate = date, ExpectedGuests = 5, StartTime = TimeSpan.FromHours(13), EndTime = TimeSpan.FromHours(14)
    };
    store.SaveEvent(item);
    var main = new MainViewModel(store, new TestDialogs(), admin, () => { });
    main.NavigateCommand.Execute("Events");
    var events = (EventsViewModel)main.CurrentPage;
    events.Selected = events.Rows.Single(entry => entry.Id == item.Id);
    events.BookRoomCommand.Execute(null);
    var bookings = (BookingsViewModel)main.CurrentPage;
    bookings.SelectedRoom = bookings.Rooms.Single(entry => entry.Id == room.Id);
    bookings.CustomerPhone = "555-0110";
    bookings.EndTime = "14:30";
    Check("Event action opens a linked booking with a live price", () =>
        bookings.SelectedEvent?.Id == item.Id && bookings.BookingDate == date && bookings.TotalAmount == 150m);
    bookings.SaveCommand.Execute(null);
    Check("Booking form saves its linked event", () => store.Bookings().Any(entry => entry.EventId == item.Id && entry.TotalAmount == 150m));
    bookings.StatusFilter = BookingRules.Completed;
    bookings.DateFilter = date;
    Check("Status and date filters combine", () => bookings.Rows.Count == 1 && bookings.Rows[0].Id == replacement.Id);
    store.DeleteEvent(item.Id);
    Check("Event deletion unlinks and preserves booking", () => store.Bookings().Any(entry =>
        entry.RoomId == room.Id && entry.StartTime == TimeSpan.FromHours(13) && entry.EventId == null));

    using var gate = new Barrier(2);
    var attempts = Enumerable.Range(0, 2).Select(_ => Task.Run(() =>
    {
        gate.SignalAndWait();
        try
        {
            new BookingStore(path, UserRole.Admin).SaveBooking(Slot(16, 17));
            return true;
        }
        catch (BookingException error) when (error.Message.Contains("already has a booking", StringComparison.Ordinal))
        {
            return false;
        }
    })).ToArray();
    Check("Concurrent writers cannot both book the same slot", () => Task.WhenAll(attempts).GetAwaiter().GetResult().Count(result => result) == 1);

    room.IsAvailable = false;
    store.SaveRoom(room);
    Reject("Unavailable room blocks new reservations", () => store.SaveBooking(Slot(18, 19)), "unavailable");
    Reject("Referenced rooms cannot be deleted", () => store.DeleteRoom(room.Id), "booking history");
    var unused = new Room { RoomNumber = "unused", Name = "Unused room", Type = "Meeting", Capacity = 4 };
    store.SaveRoom(unused);
    store.DeleteRoom(unused.Id);
    Check("Unreferenced room can be deleted", () => !store.Rooms().Any(entry => entry.Id == unused.Id));
}
finally
{
    SqliteConnection.ClearAllPools();
    directory.Delete(true);
}

static void Check(string name, Func<bool> check)
{
    if (!check())
        throw new InvalidOperationException($"FAILED: {name}");
    Console.WriteLine($"PASS: {name}");
}

static void Reject(string name, Action action, string expected)
{
    Check(name, () =>
    {
        try
        {
            action();
            return false;
        }
        catch (BookingException error)
        {
            return error.Message.Contains(expected, StringComparison.Ordinal);
        }
    });
}

sealed class TestDialogs : IUserDialogs
{
    public bool Confirm(string message) => true;
}
