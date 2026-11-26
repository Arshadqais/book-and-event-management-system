namespace BookingDesk.Models;

public sealed class Booking
{
    public int Id { get; set; }
    public string CustomerName { get; set; } = "";
    public string CustomerPhone { get; set; } = "";
    public int RoomId { get; set; }
    public Room Room { get; set; } = null!;
    public int? EventId { get; set; }
    public Event? Event { get; set; }
    public DateTime BookingDate { get; set; } = DateTime.Today;
    public TimeSpan StartTime { get; set; } = TimeSpan.FromHours(9);
    public TimeSpan EndTime { get; set; } = TimeSpan.FromHours(10);
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = "Pending";
}
