using Windows.Devices.Bluetooth.Advertisement;

namespace EdifierMrVolume.Core.Tests;

/// <summary>How the app scans for a speaker it doesn't find.</summary>
public class ScanPlanTests
{
    [Fact]
    public void Starts_active_then_listens_with_a_short_active_step_every_minute()
    {
        var steps = ScanPlan.Steps().Take(5).ToArray();

        Assert.Equal((BluetoothLEScanningMode.Active, TimeSpan.FromSeconds(30)), steps[0]);
        for (var i = 1; i < 5; i += 2)
        {
            Assert.Equal(BluetoothLEScanningMode.Passive, steps[i].Mode);
            Assert.Equal((BluetoothLEScanningMode.Active, TimeSpan.FromSeconds(5)), steps[i + 1]);
            Assert.Equal(TimeSpan.FromMinutes(1), steps[i].Length + steps[i + 1].Length);
        }
    }

    [Fact]
    public void Goes_on_for_as_long_as_the_search_lasts() =>
        Assert.Equal(BluetoothLEScanningMode.Passive, ScanPlan.Steps().ElementAt(10_001).Mode);
}
