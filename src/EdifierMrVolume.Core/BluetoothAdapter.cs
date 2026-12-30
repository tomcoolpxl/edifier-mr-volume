using System.Diagnostics;
using System.Runtime.InteropServices;
using Windows.Devices.Radios;

namespace EdifierMrVolume.Core;

/// <summary>
/// The PC's Bluetooth adapter, for when it, not the speaker, is the problem. Some USB adapters
/// (a TP-Link UB500 here, Realtek inside) now and then stop answering Windows' commands: they
/// still hear advertisements, so the speaker is found, but no connection opens until the adapter
/// is reset. Windows logs each unanswered command in the System log (BTHUSB event 3, "A command
/// sent to the adapter has timed out. The adapter did not respond."), and turning Bluetooth off
/// and on resets the adapter.
/// </summary>
public static partial class BluetoothAdapter
{
    /// <summary>
    /// How many commands the adapter left unanswered since <paramref name="since"/>, by Windows'
    /// System log (BTHUSB event 3). Reading that log needs no admin rights. 0 if it can't be read.
    /// </summary>
    public static int TimeoutsSince(DateTimeOffset since)
    {
        var ms = Math.Max(1, (long)(DateTimeOffset.Now - since).TotalMilliseconds);
        var query = $"*[System[Provider[@Name='BTHUSB'] and EventID=3 and TimeCreated[timediff(@SystemTime) <= {ms}]]]";
        var results = EvtQuery(0, "System", query, EvtQueryChannelPath);
        if (results == 0) return 0;
        try
        {
            var count = 0;
            var events = new nint[16];
            while (EvtNext(results, (uint)events.Length, events, uint.MaxValue, 0, out var returned))
            {
                for (var i = 0; i < returned; i++) EvtClose(events[i]);
                count += (int)returned;
            }
            return count;
        }
        finally
        {
            EvtClose(results);
        }
    }

    /// <summary>
    /// Turns Bluetooth off and on (Windows.Devices.Radios, no admin rights), which resets an
    /// adapter that stopped answering; every Bluetooth device drops for those seconds. Leaves
    /// Bluetooth alone when it isn't on, and always turns it back on. A step that hangs is given
    /// up after <see cref="StepTimeout"/>. Says what happened, for the log.
    /// </summary>
    public static async Task<(bool Done, string Outcome)> ResetAsync()
    {
        var access = await Radio.RequestAccessAsync().AsTask().ConfigureAwait(false);
        if (access != RadioAccessStatus.Allowed) return (false, $"not allowed ({access})");
        var radios = await Radio.GetRadiosAsync().AsTask().ConfigureAwait(false);
        var radio = radios.FirstOrDefault(r => r.Kind == RadioKind.Bluetooth);
        if (radio is null) return (false, "no Bluetooth radio found");
        if (radio.State != RadioState.On) return (false, $"Bluetooth is {radio.State}, left alone");

        var clock = Stopwatch.StartNew();
        var (off, on) = await TurnOffAndOnAsync(
            async (state, ct) => (await radio.SetStateAsync(state ? RadioState.On : RadioState.Off).AsTask(ct).ConfigureAwait(false)).ToString(),
            () => radio.State == RadioState.On, StepTimeout, Pause).ConfigureAwait(false);
        return (true, $"off {off}, on {on}, {clock.Elapsed.TotalSeconds:0.0} s, now {radio.State}");
    }

    /// <summary>
    /// Off, then on again until <paramref name="isOn"/> says it is, whatever goes wrong meanwhile:
    /// nobody may be there to turn it on by hand, and a Bluetooth mouse or keyboard may be the way
    /// to do it. Returns how the last try of each went.
    /// </summary>
    internal static async Task<(string Off, string On)> TurnOffAndOnAsync(
        Func<bool, CancellationToken, Task<string>> set, Func<bool> isOn, TimeSpan limit, TimeSpan pause)
    {
        // An adapter that stopped answering takes a while to turn off (11 s here).
        var off = await TryAsync(false).ConfigureAwait(false);
        var on = "?";
        for (var attempt = 0; attempt < TurnOnTries; attempt++)
        {
            await Task.Delay(pause).ConfigureAwait(false);
            // From the second try on: it may have come on since, also after a try that failed.
            if (attempt > 0 && isOn()) break;
            on = await TryAsync(true).ConfigureAwait(false);
        }
        return (off, on);

        async Task<string> TryAsync(bool state)
        {
            // Cancelled when given up, so a late "off" doesn't follow the "on".
            using var giveUp = new CancellationTokenSource();
            try
            {
                return await set(state, giveUp.Token).WaitAsync(limit).ConfigureAwait(false);
            }
            catch (TimeoutException)
            {
                giveUp.Cancel();
                return "timed out";
            }
            catch (Exception ex)
            {
                return $"failed ({ex.Message})";
            }
        }
    }

    private const int TurnOnTries = 5;

    /// <summary>How long one step of <see cref="ResetAsync"/> may take before it is given up.</summary>
    public static readonly TimeSpan StepTimeout = TimeSpan.FromSeconds(30);

    private static readonly TimeSpan Pause = TimeSpan.FromSeconds(2);

    /// <summary>The longest <see cref="ResetAsync"/> can take, when every step hangs.</summary>
    public static readonly TimeSpan LongestReset = (TurnOnTries + 1) * StepTimeout + TurnOnTries * Pause;

    private const uint EvtQueryChannelPath = 0x1;

    [LibraryImport("wevtapi.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint EvtQuery(nint session, string path, string query, uint flags);

    [LibraryImport("wevtapi.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool EvtNext(nint resultSet, uint eventsSize, [Out] nint[] events, uint timeout, uint flags, out uint returned);

    [LibraryImport("wevtapi.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool EvtClose(nint handle);
}

/// <summary>
/// When the app turns Bluetooth off and on for an adapter that stopped answering: only after
/// several failed connections to a speaker that was found each time, only when Windows logged
/// unanswered adapter commands, and at most once in <see cref="MinInterval"/>, since each reset
/// briefly drops every Bluetooth device (headphones, a mouse). Windows' log is read at most once
/// in <see cref="CheckInterval"/>; nothing here runs while the speaker is connected.
/// </summary>
public sealed class AdapterRecovery
{
    /// <summary>Failed connections in a row, the speaker found each time, before the adapter is suspected.</summary>
    public const int FailuresBeforeCheck = 3;

    /// <summary>Unanswered commands from this long before the link was lost still count: they may have broken it.</summary>
    public static readonly TimeSpan Lookback = TimeSpan.FromMinutes(10);

    public static readonly TimeSpan MinInterval = TimeSpan.FromMinutes(30);

    public static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(1);

    private DateTimeOffset? _lastTry;
    private DateTimeOffset? _lastCheck;

    /// <summary>From when unanswered adapter commands count: shortly before the link was lost, or since the last reset.</summary>
    public DateTimeOffset CountFrom { get; private set; }

    public AdapterRecovery(DateTimeOffset now) => CountFrom = now - Lookback;

    /// <summary>The adapter is the likely problem, by the last read of Windows' log.</summary>
    public bool Suspect { get; private set; }

    /// <summary>Unanswered adapter commands found by the last read of Windows' log.</summary>
    public int Timeouts { get; private set; }

    /// <summary>The link was lost (or the app started looking): count commands from a little before.</summary>
    public void LinkLost(DateTimeOffset now)
    {
        CountFrom = now - Lookback;
        Suspect = false;
    }

    /// <summary>The adapter is the likely problem: connections keep failing and Windows logged unanswered commands.</summary>
    public static bool AdapterSuspect(int failedConnects, int adapterTimeouts) =>
        failedConnects >= FailuresBeforeCheck && adapterTimeouts > 0;

    /// <summary>Time to read Windows' log again; true marks it read now.</summary>
    public bool MayCheck(DateTimeOffset now)
    {
        if (_lastCheck is { } last && now - last < CheckInterval) return false;
        _lastCheck = now;
        return true;
    }

    /// <summary>What a read of Windows' log found, with the failed connections so far.</summary>
    public void Checked(int failedConnects, int adapterTimeouts)
    {
        Timeouts = adapterTimeouts;
        Suspect = AdapterSuspect(failedConnects, adapterTimeouts);
    }

    public bool MayReset(DateTimeOffset now) => _lastTry is not { } last || now - last >= MinInterval;

    /// <summary>A reset was tried and has ended: wait before the next, and count only commands left unanswered after it.</summary>
    public void Tried(DateTimeOffset now)
    {
        _lastTry = now;
        CountFrom = now;
        Suspect = false;
    }
}
