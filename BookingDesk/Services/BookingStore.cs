using BookingDesk.Data;
using BookingDesk.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace BookingDesk.Services;

public sealed class BookingStore
{
    private readonly DbContextOptions<AppDbContext> options;

    public bool IsAdmin { get; }

    public BookingStore(string databasePath, UserRole role)
    {
        IsAdmin = role == UserRole.Admin;
        var connection = new SqliteConnectionStringBuilder { DataSource = databasePath, ForeignKeys = true };
        options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection.ToString()).Options;
    }

    private AppDbContext Open() => new(options);

    public void Initialize()
    {
        using var db = Open();
        db.Database.EnsureCreated();
        using var transaction = db.Database.BeginTransaction();
        db.Database.ExecuteSqlRaw("CREATE TABLE IF NOT EXISTS AppInitialization (Id INTEGER PRIMARY KEY)");
        if (db.Database.ExecuteSqlRaw("INSERT OR IGNORE INTO AppInitialization (Id) VALUES (1)") == 1
            && !db.Rooms.Any() && !db.Events.Any() && !db.Bookings.Any())
        {
            var today = DateTime.Today;
            var conference = new Room { RoomNumber = "101", Name = "Conference Room A", Type = "Conference", Capacity = 28, HourlyRate = 80 };
            var hall = new Room { RoomNumber = "201", Name = "Grand Hall", Type = "Banquet", Capacity = 120, HourlyRate = 240 };
            db.Rooms.AddRange(conference, hall,
                new Room { RoomNumber = "102", Name = "Meeting Room B", Type = "Meeting", Capacity = 10, HourlyRate = 45 },
                new Room { RoomNumber = "301", Name = "Deluxe Suite", Type = "Guest Room", Capacity = 4, HourlyRate = 65, IsAvailable = false });

            var workshop = new Event
            {
                Title = "Planning workshop", OrganizerName = "Avery Morgan", OrganizerContact = "avery@example.com",
                EventDate = today.AddDays(2), StartTime = TimeSpan.FromHours(10), EndTime = TimeSpan.FromHours(12), ExpectedGuests = 18
            };
            db.Events.Add(workshop);
            db.Bookings.AddRange(
                new Booking
                {
                    Room = conference, CustomerName = "Jordan Lee", CustomerPhone = "202-555-0141",
                    BookingDate = today, StartTime = TimeSpan.FromHours(9), EndTime = TimeSpan.FromHours(10),
                    Status = BookingRules.Confirmed, TotalAmount = conference.HourlyRate
                },
                new Booking
                {
                    Room = conference, Event = workshop, CustomerName = workshop.OrganizerName, CustomerPhone = "202-555-0152",
                    BookingDate = workshop.EventDate, StartTime = workshop.StartTime, EndTime = workshop.EndTime,
                    Status = BookingRules.Pending, TotalAmount = conference.HourlyRate * 2
                });
            db.SaveChanges();
        }

        transaction.Commit();
    }

    public List<Room> Rooms()
    {
        using var db = Open();
        return db.Rooms.AsNoTracking().OrderBy(room => room.RoomNumber).ToList();
    }

    public List<Event> Events()
    {
        using var db = Open();
        return db.Events.AsNoTracking().OrderBy(item => item.EventDate).ThenBy(item => item.StartTime).ToList();
    }

    public List<Booking> Bookings()
    {
        using var db = Open();
        return db.Bookings.AsNoTracking().Include(item => item.Room).Include(item => item.Event)
            .OrderBy(item => item.BookingDate).ThenBy(item => item.StartTime).ToList();
    }

    public void SaveRoom(Room room)
    {
        RequireAdmin();
        room.RoomNumber = Required(room.RoomNumber, "Room number");
        room.Name = Required(room.Name, "Room name");
        if (!BookingRules.RoomTypes.Contains(room.Type) || room.Capacity <= 0 ||
            room.HourlyRate < 0 || room.HourlyRate > 1_000_000m || decimal.Round(room.HourlyRate, 2) != room.HourlyRate)
            throw new BookingException("Choose a room type, enter a positive capacity, and use a rate from 0 to 1,000,000 with up to two decimal places.");

        using var db = Open();
        using var transaction = db.Database.BeginTransaction();
        if (db.Rooms.Any(other => other.Id != room.Id && other.RoomNumber == room.RoomNumber))
            throw new BookingException("That room number is already in use.");

        Save(db, room, room.Id);
        transaction.Commit();
    }

    public void DeleteRoom(int id)
    {
        RequireAdmin();
        using var db = Open();
        using var transaction = db.Database.BeginTransaction();
        var room = db.Rooms.Find(id) ?? throw new BookingException("The room no longer exists.");
        if (db.Bookings.Any(item => item.RoomId == id))
            throw new BookingException("This room has booking history. Mark it unavailable to retire it.");
        db.Remove(room);
        db.SaveChanges();
        transaction.Commit();
    }

    public void SaveEvent(Event item)
    {
        RequireAdmin();
        item.Title = Required(item.Title, "Event title");
        item.OrganizerName = Required(item.OrganizerName, "Organizer name");
        item.OrganizerContact = Required(item.OrganizerContact, "Organizer contact");
        if (item.ExpectedGuests <= 0)
            throw new BookingException("Enter a positive guest count.");
        item.EventDate = item.EventDate.Date;
        ValidateSchedule(item.EventDate, item.StartTime, item.EndTime);
        using var db = Open();
        Save(db, item, item.Id);
    }

    public void DeleteEvent(int id)
    {
        RequireAdmin();
        using var db = Open();
        var item = db.Events.Find(id) ?? throw new BookingException("The event no longer exists.");
        db.Remove(item);
        db.SaveChanges();
    }

    public void SaveBooking(Booking item)
    {
        if (!IsAdmin && (item.Id != 0 || item.Status != BookingRules.Pending))
            throw new BookingException("Employees can create pending bookings. An admin can edit or change their status.");
        item.CustomerName = Required(item.CustomerName, "Customer name");
        item.CustomerPhone = Required(item.CustomerPhone, "Customer phone");
        item.BookingDate = item.BookingDate.Date;
        ValidateSchedule(item.BookingDate, item.StartTime, item.EndTime);
        if (!BookingRules.Statuses.Contains(item.Status))
            throw new BookingException("Choose a booking status.");

        using var db = Open();
        using var transaction = db.Database.BeginTransaction();
        var room = db.Rooms.Find(item.RoomId) ?? throw new BookingException("Choose a room.");
        var existing = item.Id == 0 ? null : db.Bookings.AsNoTracking().SingleOrDefault(other => other.Id == item.Id);
        var scheduleChanged = existing is null || existing.RoomId != item.RoomId ||
            existing.BookingDate != item.BookingDate || existing.StartTime != item.StartTime || existing.EndTime != item.EndTime;
        if (!room.IsAvailable && item.Status != BookingRules.Cancelled &&
            (scheduleChanged || existing?.Status == BookingRules.Cancelled))
            throw new BookingException("This room is unavailable for new reservations.");
        if (item.EventId is int eventId && !db.Events.Any(other => other.Id == eventId))
            throw new BookingException("The selected event no longer exists. Choose another event or leave it blank.");

        ValidateConflict(db, item, room);
        item.TotalAmount = scheduleChanged ? BookingRules.Amount(room.HourlyRate, item.StartTime, item.EndTime) : existing!.TotalAmount;
        Save(db, item, item.Id);
        transaction.Commit();
    }

    public void SetBookingStatus(int id, string status)
    {
        RequireAdmin();
        if (!BookingRules.Statuses.Contains(status))
            throw new BookingException("Choose a booking status.");
        using var db = Open();
        using var transaction = db.Database.BeginTransaction();
        var item = db.Bookings.Include(other => other.Room).SingleOrDefault(other => other.Id == id)
            ?? throw new BookingException("The booking no longer exists.");
        if (item.Status == BookingRules.Cancelled && status != BookingRules.Cancelled && !item.Room.IsAvailable)
            throw new BookingException("This room is unavailable for new reservations.");
        item.Status = status;
        ValidateConflict(db, item, item.Room);
        db.SaveChanges();
        transaction.Commit();
    }

    private void RequireAdmin()
    {
        if (!IsAdmin)
            throw new BookingException("This action requires an admin account.");
    }

    private static void ValidateConflict(AppDbContext db, Booking item, Room room)
    {
        if (item.Status == BookingRules.Cancelled)
            return;
        if (db.Bookings.Any(other => other.Id != item.Id && other.RoomId == item.RoomId &&
            other.BookingDate == item.BookingDate && other.Status != BookingRules.Cancelled &&
            other.StartTime < item.EndTime && item.StartTime < other.EndTime))
            throw new BookingException($"{room.DisplayName} already has a booking during that time. Choose another room or time.");
    }

    private static void Save<T>(AppDbContext db, T item, int id) where T : class
    {
        if (id == 0)
            db.Add(item);
        else
        {
            var tracked = db.Set<T>().Find(id) ?? throw new BookingException("This record no longer exists.");
            db.Entry(tracked).CurrentValues.SetValues(item);
        }
        db.SaveChanges();
    }

    private static string Required(string? value, string label) =>
        string.IsNullOrWhiteSpace(value) ? throw new BookingException($"{label} is required.") : value.Trim();

    private static void ValidateSchedule(DateTime date, TimeSpan start, TimeSpan end)
    {
        if (date == default || !BookingRules.ValidRange(start, end))
            throw new BookingException("Choose a date and enter a same-day time range with the end after the start.");
    }
}
