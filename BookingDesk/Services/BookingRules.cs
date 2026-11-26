using System.Globalization;

namespace BookingDesk.Services;

public static class BookingRules
{
    public const string Pending = "Pending";
    public const string Confirmed = "Confirmed";
    public const string Cancelled = "Cancelled";
    public const string Completed = "Completed";

    public static IReadOnlyList<string> Statuses { get; } = Array.AsReadOnly(new[] { Pending, Confirmed, Cancelled, Completed });
    public static IReadOnlyList<string> RoomTypes { get; } =
        Array.AsReadOnly(new[] { "Conference", "Banquet", "Meeting", "Guest Room" });

    public static bool TryTime(string? text, out TimeSpan time) =>
        TimeSpan.TryParseExact(text, @"hh\:mm", CultureInfo.InvariantCulture, out time);

    public static string FormatTime(TimeSpan time) => time.ToString(@"hh\:mm", CultureInfo.InvariantCulture);

    public static bool ValidRange(TimeSpan start, TimeSpan end) =>
        start >= TimeSpan.Zero && end > start && end < TimeSpan.FromDays(1);

    public static decimal Amount(decimal rate, TimeSpan start, TimeSpan end) =>
        Math.Round(rate * (end - start).Ticks / TimeSpan.TicksPerHour, 2, MidpointRounding.AwayFromZero);
}

public sealed class BookingException(string message) : Exception(message);
