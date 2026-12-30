namespace EdifierMrVolume.Core.Tests;

/// <summary>Turning Bluetooth off and on must never leave it off, whatever the adapter does.</summary>
public class BluetoothAdapterTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromMilliseconds(50);
    private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(1);

    private bool _on = true;
    private readonly List<bool> _asked = [];

    private Task<(string Off, string On)> Reset(Func<bool, CancellationToken, Task<string>> set) =>
        BluetoothAdapter.TurnOffAndOnAsync((state, ct) =>
        {
            _asked.Add(state);
            return set(state, ct);
        }, () => _on, Limit, Pause);

    private Task<string> Obey(bool state)
    {
        _on = state;
        return Task.FromResult("Allowed");
    }

    [Fact]
    public async Task Off_and_on_once_when_all_goes_well()
    {
        Assert.Equal(("Allowed", "Allowed"), await Reset((state, _) => Obey(state)));
        Assert.Equal([false, true], _asked);
    }

    [Fact]
    public async Task Turned_on_again_after_errors()
    {
        var failures = 2;
        await Reset((state, _) => state && failures-- > 0 ? throw new InvalidOperationException("device gone") : Obey(state));
        Assert.True(_on);
        Assert.Equal([false, true, true, true], _asked);
    }

    [Fact]
    public async Task Turned_on_also_when_turning_off_fails() =>
        Assert.Equal("Allowed", (await Reset((state, _) => state ? Obey(true) : Task.FromException<string>(new IOException("x")))).On);

    /// <summary>Windows may say yes and leave it off.</summary>
    [Fact]
    public async Task Believes_the_state_not_the_answer()
    {
        var ignored = 1;
        await Reset((state, _) => state && ignored-- > 0 ? Task.FromResult("Allowed") : Obey(state));
        Assert.True(_on);
        Assert.Equal([false, true, true], _asked);
    }

    [Fact]
    public async Task A_hanging_turn_off_is_cancelled_so_it_cannot_follow_the_turn_on()
    {
        CancellationToken off = default;
        var (outcome, _) = await Reset((state, ct) =>
        {
            if (state) return Obey(true);
            off = ct;
            return new TaskCompletionSource<string>().Task;
        });
        Assert.Equal("timed out", outcome);
        Assert.True(off.IsCancellationRequested);
        Assert.True(_on);
    }

    [Fact]
    public async Task Gives_up_after_five_tries()
    {
        await Reset((state, _) => state ? Task.FromResult("DeniedBySystem") : Obey(false));
        Assert.Equal(5, _asked.Count(state => state));
    }
}
