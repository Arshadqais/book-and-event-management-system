namespace BookingDesk.Models;

public sealed class Event
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string OrganizerName { get; set; } = "";
    public string OrganizerContact { get; set; } = "";
    public DateTime EventDate { get; set; } = DateTime.Today;
    public TimeSpan StartTime { get; set; } = TimeSpan.FromHours(9);
    public TimeSpan EndTime { get; set; } = TimeSpan.FromHours(10);
    public int ExpectedGuests { get; set; }
}
