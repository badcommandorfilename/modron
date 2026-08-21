namespace Modron.Domain.Time;

/// <summary>Maps an instant to a game day, using the party zone and reset hour.</summary>
public sealed record PartyCalendar
{
    public const int DefaultResetHour = 4;

    public PartyCalendar(TimeZoneInfo zone, int ResetHour = DefaultResetHour)
    {
        ArgumentNullException.ThrowIfNull(zone);

        if (ResetHour is < 0 or > 23)
        {
            throw new ArgumentOutOfRangeException(nameof(ResetHour), ResetHour, "The reset hour is 0 to 23.");
        }

        Zone = zone;
        this.ResetHour = ResetHour;
    }

    public TimeZoneInfo Zone { get; }

    public int ResetHour { get; }

    /// <summary>The day that owns this instant. A late night belongs to the day before.</summary>
    public DateOnly GameDay(DateTimeOffset instant)
    {
        var local = TimeZoneInfo.ConvertTime(instant, Zone);
        var shifted = local.AddHours(-ResetHour);

        return DateOnly.FromDateTime(shifted.DateTime);
    }
}
