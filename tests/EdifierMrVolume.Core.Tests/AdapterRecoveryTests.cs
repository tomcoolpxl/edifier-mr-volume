namespace EdifierMrVolume.Core.Tests;

/// <summary>When the app turns Bluetooth off and on for a stuck adapter, and how often it reads Windows' log.</summary>
public class AdapterRecoveryTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 12, 18, 57, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(2, 5, false)]  // too few failed connections yet
    [InlineData(3, 0, false)]  // failing, but the adapter answered every command: the speaker or another device
    [InlineData(3, 1, true)]
    [InlineData(150, 8, true)]
    public void Suspects_the_adapter_only_with_failed_connections_and_logged_timeouts(int failed, int timeouts, bool suspect) =>
        Assert.Equal(suspect, AdapterRecovery.AdapterSuspect(failed, timeouts));

    [Fact]
    public void Counts_timeouts_from_shortly_before_the_link_was_lost()
    {
        var recovery = new AdapterRecovery(Start);
        Assert.Equal(Start - AdapterRecovery.Lookback, recovery.CountFrom);
        recovery.LinkLost(Start.AddHours(1));
        Assert.Equal(Start.AddHours(1) - AdapterRecovery.Lookback, recovery.CountFrom);
    }

    [Fact]
    public void Reads_the_log_at_most_once_a_minute()
    {
        var recovery = new AdapterRecovery(Start);
        Assert.True(recovery.MayCheck(Start));
        Assert.False(recovery.MayCheck(Start.AddSeconds(30)));
        Assert.True(recovery.MayCheck(Start.AddMinutes(1)));
    }

    [Fact]
    public void Resets_at_most_every_half_hour_and_counts_only_newer_timeouts_after()
    {
        var recovery = new AdapterRecovery(Start);
        recovery.Checked(3, 1);
        Assert.True(recovery.Suspect);
        Assert.True(recovery.MayReset(Start));

        recovery.Tried(Start);
        Assert.False(recovery.Suspect);
        Assert.Equal(Start, recovery.CountFrom);
        Assert.False(recovery.MayReset(Start.AddMinutes(29)));
        Assert.True(recovery.MayReset(Start.AddMinutes(30)));
    }

    [Fact]
    public void A_lost_link_clears_the_suspicion()
    {
        var recovery = new AdapterRecovery(Start);
        recovery.Checked(5, 2);
        recovery.LinkLost(Start.AddMinutes(5));
        Assert.False(recovery.Suspect);
    }
}
