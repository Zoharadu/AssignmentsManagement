namespace Assignments.Core.Time;

public static class IsraelBusinessDate
{
    private static readonly TimeZoneInfo IsraelTimeZone = CreateIsraelTimeZone();

    public static DateOnly FromUtc(DateTime utcTimestamp)
    {
        if (utcTimestamp.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Timestamp must be in UTC.", nameof(utcTimestamp));
        }

        var israelTimestamp = TimeZoneInfo.ConvertTimeFromUtc(utcTimestamp, IsraelTimeZone);
        return DateOnly.FromDateTime(israelTimestamp);
    }

    private static TimeZoneInfo CreateIsraelTimeZone()
    {
        if (TimeZoneInfo.TryFindSystemTimeZoneById("Asia/Jerusalem", out var timeZone))
        {
            return timeZone;
        }

        return TimeZoneInfo.FindSystemTimeZoneById("Israel Standard Time");
    }
}
