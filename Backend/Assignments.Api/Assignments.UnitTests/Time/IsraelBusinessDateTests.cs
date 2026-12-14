using Assignments.Core.Time;
using Xunit;

namespace Assignments.UnitTests.Time;

public sealed class IsraelBusinessDateTests
{
    [Theory]
    [InlineData(2026, 12, 14, 21, 59, 2026, 12, 14)]
    [InlineData(2026, 12, 14, 22, 0, 2026, 12, 15)]
    [InlineData(2026, 7, 1, 20, 59, 2026, 7, 1)]
    [InlineData(2026, 7, 1, 21, 0, 2026, 7, 2)]
    public void FromUtc_AroundIsraelDayBoundary_ReturnsIsraelCalendarDate(
        int utcYear,
        int utcMonth,
        int utcDay,
        int utcHour,
        int utcMinute,
        int expectedYear,
        int expectedMonth,
        int expectedDay)
    {
        var utcTimestamp = new DateTime(
            utcYear,
            utcMonth,
            utcDay,
            utcHour,
            utcMinute,
            0,
            DateTimeKind.Utc);

        var result = IsraelBusinessDate.FromUtc(utcTimestamp);

        Assert.Equal(new DateOnly(expectedYear, expectedMonth, expectedDay), result);
    }
}
