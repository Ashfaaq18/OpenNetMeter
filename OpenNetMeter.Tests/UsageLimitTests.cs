using OpenNetMeter.Models;
using OpenNetMeter.ViewModels;

namespace OpenNetMeter.Tests;

public class UsageLimitTests
{
    internal static UsageLimit Limit(
        bool enabled = true, string profile = "Wi-Fi(Home)", double amount = 1000, int unit = UsageLimit.UnitMegabytes,
        bool decimalUnits = true, int period = UsageLimit.PeriodMonthly, int resetDay = 1,
        bool warningEnabled = true, int warningPercent = 80) =>
        UsageLimit.Create(enabled, profile, amount, unit, decimalUnits, period, resetDay, warningEnabled, warningPercent);

    [Theory]
    [InlineData(50, UsageLimit.UnitGigabytes, false, 53_687_091_200)]
    [InlineData(50, UsageLimit.UnitGigabytes, true, 50_000_000_000)]
    [InlineData(1.5, UsageLimit.UnitGigabytes, false, 1_610_612_736)]
    [InlineData(500, UsageLimit.UnitMegabytes, false, 524_288_000)]
    [InlineData(500, UsageLimit.UnitMegabytes, true, 500_000_000)]
    public void LimitBytes_FollowsTheUnitAndHowAGigabyteIsCounted(double amount, int unit, bool decimalUnits, long expected)
    {
        Assert.Equal(expected, Limit(amount: amount, unit: unit, decimalUnits: decimalUnits).LimitBytes);
    }

    [Theory]
    // today, reset day, period start, next reset
    [InlineData("2026-12-23", 1, "2026-12-01", "2027-01-01")]
    [InlineData("2026-12-23", 15, "2026-12-15", "2027-01-15")]
    [InlineData("2026-12-14", 15, "2026-11-15", "2026-12-15")]
    [InlineData("2026-12-15", 15, "2026-12-15", "2027-01-15")]
    [InlineData("2027-01-10", 15, "2026-12-15", "2027-01-15")]
    // Months without the reset day use their last day.
    [InlineData("2027-02-27", 31, "2027-01-31", "2027-02-28")]
    [InlineData("2027-02-28", 31, "2027-02-28", "2027-03-31")]
    [InlineData("2027-03-30", 31, "2027-02-28", "2027-03-31")]
    [InlineData("2028-02-29", 30, "2028-02-29", "2028-03-30")]
    [InlineData("2027-04-30", 31, "2027-04-30", "2027-05-31")]
    public void MonthlyPeriod_StartsOnTheResetDay(string today, int resetDay, string start, string next)
    {
        var limit = Limit(resetDay: resetDay);

        var actualStart = limit.GetPeriodStart(DateTime.Parse(today).AddHours(13));

        Assert.Equal(DateTime.Parse(start), actualStart);
        Assert.Equal(DateTime.Parse(next), limit.GetNextReset(actualStart));
    }

    [Fact]
    public void MonthlyPeriods_CoverEveryDayExactlyOnce()
    {
        for (var resetDay = 1; resetDay <= 31; resetDay++)
        {
            var limit = Limit(resetDay: resetDay);
            for (var day = new DateTime(2027, 1, 1); day < new DateTime(2029, 1, 1); day = day.AddDays(1))
            {
                var start = limit.GetPeriodStart(day);
                var next = limit.GetNextReset(start);
                Assert.InRange(day, start, next.AddDays(-1));
                Assert.Equal(next, limit.GetPeriodStart(next));
            }
        }
    }

    [Fact]
    public void DailyPeriod_IsTheDayItself()
    {
        var limit = Limit(period: UsageLimit.PeriodDaily, resetDay: 15);
        var start = limit.GetPeriodStart(new DateTime(2026, 12, 31, 23, 59, 0));

        Assert.Equal(new DateTime(2026, 12, 31), start);
        Assert.Equal(new DateTime(2027, 1, 1), limit.GetNextReset(start));
    }

    [Theory]
    [InlineData(799_999_999, true, 0)]
    [InlineData(800_000_000, true, 1)]
    [InlineData(999_999_999, true, 1)]
    [InlineData(1_000_000_000, true, 2)]
    [InlineData(5_000_000_000, true, 2)]
    [InlineData(999_999_999, false, 0)]
    [InlineData(1_000_000_000, false, 2)]
    public void GetLevel_ComparesUsageWithTheWarningAndTheLimit(long used, bool warningEnabled, int expected)
    {
        Assert.Equal((UsageLimitLevel)expected, Limit(warningEnabled: warningEnabled).GetLevel(used));
    }

    [Fact]
    public void Create_PutsHandEditedValuesBackInRange()
    {
        var limit = UsageLimit.Create(true, null, -5, 9, false, 7, 99, true, 0);

        Assert.Equal(string.Empty, limit.Profile);
        Assert.False(limit.IsActive);
        Assert.Equal(UsageLimit.MinAmount, limit.Amount);
        Assert.Equal(UsageLimit.UnitGigabytes, limit.Unit);
        Assert.Equal(UsageLimit.PeriodMonthly, limit.Period);
        Assert.Equal(31, limit.ResetDay);
        Assert.Equal(1, limit.WarningPercent);
        Assert.True(limit.LimitBytes > 0);
        Assert.Equal(UsageLimit.MinAmount, UsageLimit.NormalizeAmount(double.NaN));
    }

    [Fact]
    public void FormatBytes_CanCountInThousandsAndStopAtAUnit()
    {
        Assert.Equal("50 GB", ByteSizeFormatter.FormatBytes(50_000_000_000, true, "GB"));
        Assert.Equal("1200 GB", ByteSizeFormatter.FormatBytes(1_200_000_000_000, true, "GB"));
        Assert.Equal("40 MB", ByteSizeFormatter.FormatBytes(40_000_000, true, "GB"));
        Assert.Equal("1 TB", ByteSizeFormatter.FormatBytes(1L << 40));
    }
}
