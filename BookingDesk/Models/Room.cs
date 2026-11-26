namespace BookingDesk.Models;

public sealed class Room
{
    public int Id { get; set; }
    public string RoomNumber { get; set; } = "";
    public string Name { get; set; } = "";
    public string Type { get; set; } = "Conference";
    public int Capacity { get; set; }
    public decimal HourlyRate { get; set; }
    public bool IsAvailable { get; set; } = true;
    public string DisplayName => $"{RoomNumber} · {Name}";
}
