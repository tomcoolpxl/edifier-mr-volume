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
        var off = "?";
        var on = "?";
        try
        {
            // An adapter that stopped answering takes a while to turn off (11 s here).
            off = (await radio.SetStateAsync(RadioState.Off).AsTask().WaitAsync(StepTimeout).ConfigureAwait(false)).ToString();
            await Task.Delay(TimeSpan.FromSeconds(2)).ConfigureAwait(false);
        }
        catch (TimeoutException)
        {
            off = "timed out";
        }
        finally
        {
            for (var attempt = 0; attempt < 3 && on != nameof(RadioAccessStatus.Allowed); attempt++)
            {
                if (attempt > 0) await Task.Delay(TimeSpan.FromSeconds(2)).ConfigureAwait(false);
                try
                {
                    on = (await radio.SetStateAsync(RadioState.On).AsTask().WaitAsync(StepTimeout).ConfigureAwait(false)).ToString();
                }
                catch (TimeoutException)
                {
                    on = "timed out";
                }
            }
        }
        return (true, $"off {off}, on {on}, {clock.Elapsed.TotalSeconds:0.0} s, now {radio.State}");
    }

    /// <summary>How long one step of <see cref="ResetAsync"/> may take before it is given up.</summary>
    public static readonly TimeSpan StepTimeout = TimeSpan.FromSeconds(30);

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
