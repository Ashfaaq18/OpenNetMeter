namespace OpenNetMeter.Tests;

/// <summary>The automatic unit: the largest power of 1024 that keeps the number under 1000 at one decimal.</summary>
public class NetworkSpeedTests
{
    [Theory]
    [InlineData(-5L, 0)]
    [InlineData(0L, 0)]
    [InlineData(1L, 0)]
    [InlineData(999L, 0)]
    [InlineData(1000L, 1)]                  // 1000 B reads as 0.98 KB, never as a four-digit number
    [InlineData(1023L, 1)]
    [InlineData(1024L, 1)]
    [InlineData(1024L * 1024 - 1, 2)]
    [InlineData(1024L * 1024, 2)]
    [InlineData(1L << 30, 3)]
    [InlineData((1L << 40) - 1, 4)]
    [InlineData(1L << 40, 4)]
    [InlineData(1L << 50, 5)]
    [InlineData((1L << 60) - 1, 6)]
    [InlineData(1L << 60, 6)]
    [InlineData(long.MaxValue, 6)]          // there is no unit above EB to move up to
    public void Auto_PicksTheUnitFromTheSize(long value, int expectedMagnitude)
    {
        var (adjusted, magnitude) = NetworkSpeed.GetAdjustedSize(value, SpeedMagnitude.Auto);

        Assert.Equal(expectedMagnitude, magnitude);
        Assert.Equal((decimal)value / (1L << (expectedMagnitude * 10)), adjusted);
    }

    [Fact]
    public void AFixedUnit_IsUsedWhateverTheSize()
    {
        Assert.Equal((0.5m, 1), NetworkSpeed.GetAdjustedSize(512, SpeedMagnitude.Kilo));
        Assert.Equal((2048m, 2), NetworkSpeed.GetAdjustedSize(2048L << 20, SpeedMagnitude.Mega));
    }
}
