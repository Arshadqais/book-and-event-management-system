using BookingDesk.Models;
using Microsoft.EntityFrameworkCore;

namespace BookingDesk.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Event> Events => Set<Event>();
    public DbSet<Booking> Bookings => Set<Booking>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        var rooms = model.Entity<Room>();
        rooms.Property(room => room.RoomNumber).UseCollation("NOCASE");
        rooms.HasIndex(room => room.RoomNumber).IsUnique();

        model.Entity<Event>().Property(item => item.StartTime).HasConversion<long>();
        model.Entity<Event>().Property(item => item.EndTime).HasConversion<long>();
        var bookings = model.Entity<Booking>();
        bookings.Property(item => item.StartTime).HasConversion<long>();
        bookings.Property(item => item.EndTime).HasConversion<long>();
        bookings.HasIndex(item => new { item.RoomId, item.BookingDate, item.StartTime });
        bookings.HasOne(item => item.Room).WithMany().OnDelete(DeleteBehavior.Restrict);
        bookings.HasOne(item => item.Event).WithMany().OnDelete(DeleteBehavior.SetNull);
    }
}
