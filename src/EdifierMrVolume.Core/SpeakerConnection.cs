using Windows.Devices.Bluetooth.GenericAttributeProfile;

namespace EdifierMrVolume.Core;

public enum SpeakerState
{
    /// <summary>Not trying to connect (user released the speaker, e.g. for the phone app).</summary>
    Stopped,
    /// <summary>Scanning for the speaker's BLE advertisement.</summary>
    Searching,
    /// <summary>Found it; opening the GATT control service.</summary>
    Connecting,
    /// <summary>Connected and receiving volume updates.</summary>
    Connected,
}

/// <summary>
/// A volume update. <see cref="FromSpeaker"/> is true for changes made on the speaker itself
/// (knob, phone app); false for echoes of this app's own requests and for the first reading
/// after connecting.
/// </summary>
public readonly record struct VolumeChange(VolumeLevel Level, bool FromSpeaker, bool IsFirstReading);

/// <summary>A snapshot for the Diagnose view.</summary>
public sealed record SpeakerDiagnostics(
    SpeakerState State,
    string? Model,
    string? DeviceName,
    string? Firmware,
    string? Address,
    DateTimeOffset? ConnectedSince,
    string? LastError,
    int Reconnects);

/// <summary>
/// Keeps one BLE control connection to an Edifier MR speaker open: finds it, connects, polls
/// the volume, applies volume requests and reconnects when the link drops. Events are raised
/// on a background thread.
/// </summary>
public sealed class SpeakerConnection : IAsyncDisposable
{
    /// <summary>
    /// The speaker pushes every knob step and mode change by itself (seen on an MR4.5,
    /// 2026-11-16, with nothing being asked), so the volume is only asked now and then, to notice
    /// a dead link; it used to be asked every 0.5 s.
    /// </summary>
    private static readonly TimeSpan KeepAliveInterval = TimeSpan.FromSeconds(5);
    /// <summary>The sound mode, asked as a safety net for a missed push.</summary>
    private static readonly TimeSpan ModeInterval = TimeSpan.FromSeconds(30);
    /// <summary>Three keep-alives without any answer: the link is gone.</summary>
    private static readonly TimeSpan SilenceTimeout = TimeSpan.FromSeconds(16);

    /// <summary>
    /// How long Windows may report "disconnected" before we believe it. It sometimes does so
    /// right after connecting (e.g. when another process has just released the link) while
    /// the link stays usable.
    /// </summary>
    private const long BlipGraceMs = 1500;

    /// <summary>Volume changes arriving this soon after our own request are its echo.</summary>
    private const long OwnChangeWindowMs = 1500;

    /// <summary>
    /// The waits the tests shorten: before asking an unanswered question again, for a reply, and
    /// the step of the back-off between connections.
    /// </summary>
    internal sealed record Timing(TimeSpan AskAgain, TimeSpan Reply, TimeSpan RetryStep)
    {
        public static readonly Timing Normal = new(TimeSpan.FromSeconds(3), TimeSpan.FromMilliseconds(1500), TimeSpan.FromSeconds(2));
    }

    /// <summary>
    /// How often a question is asked again when no answer came. Notifications aren't confirmed,
    /// so a reply can get lost, and what is read once per connection would then be missing until
    /// the next one.
    /// </summary>
    private const int AskAgainTimes = 3;

    /// <summary>
    /// After this many answers without a known control service, an address is left alone until the
    /// next Start. Not after one: Windows' list might be incomplete once.
    /// </summary>
    private const int UnsupportedBeforeIgnore = 3;

    private readonly ISpeakerTransport _transport;
    private readonly Timing _timing;
    private readonly Action<string> _log;
    private readonly object _gate = new();
    private readonly SemaphoreSlim _kick = new(0);
    private readonly SemaphoreSlim _wake = new(0);
    /// <summary>
    /// A command waiting to be written, and who to tell whether the speaker took it (false too
    /// when the link went before it was sent). <paramref name="ReadBack"/>: it reads a setting
    /// just written; StateChanged follows even when the value is the old one, so the panel drops a
    /// choice the speaker didn't take.
    /// </summary>
    private readonly record struct QueuedCommand(byte[] Packet, TaskCompletionSource<bool>? Answered = null, bool ReadBack = false);

    private static QueuedCommand ReadBack(byte query) => new(EdifierProtocol.BuildCommand(query), ReadBack: true);

    /// <summary>Commands waiting to be written (power saving); sent before the next poll.</summary>
    private readonly System.Collections.Concurrent.ConcurrentQueue<QueuedCommand> _outbox = new();
    private EdifierProtocol.SoundState? _sound;
    private EdifierProtocol.EqCurve? _eq;
    private bool? _powerSaving;
    private EdifierProtocol.DeviceCapabilities? _capabilities;
    private EdifierProtocol.PromptToneState? _promptTone;
    private EdifierProtocol.HdAudioCodecState? _hdAudioCodec;
    private EdifierProtocol.AudioChannelState? _audioChannel;
    private byte? _audioDecoding;
    /// <summary>EQ steps to apply; only the latest request counts (slider drags).</summary>
    private int[]? _pendingEq;
    /// <summary>Custom EQ base sound (0 = Monitor, 1 = Music) to apply, or -1.</summary>
    private int _pendingEqBase = -1;
    /// <summary>Room tuning to apply; only the latest request counts.</summary>
    private EdifierProtocol.RoomTuning? _pendingTuning;
    /// <summary>Sound mode to switch to, or -1; only the latest request counts.</summary>
    private int _pendingMode = -1;
    /// <summary>The last loop started, still awaited by the next Start if it hasn't finished.</summary>
    private Task? _lastLoop;
    /// <summary>Set while a write waits for the speaker's reply to that command.</summary>
    private TaskCompletionSource<byte[]>? _replyWaiter;
    private byte _replyCommand;
    /// <summary>Commands the speaker has answered on this link.</summary>
    private readonly HashSet<byte> _answered = [];
    private bool _asking;
    /// <summary>This app switched the speakers off; say so until they come back.</summary>
    private volatile bool _switchedOff;
    private CancellationTokenSource? _cts;
    private Task? _loop;
    private int _pendingSet = -1;
    private long _lastSetAt = long.MinValue / 2;

    private SpeakerState _state = SpeakerState.Stopped;
    private VolumeLevel? _volume;
    private string? _detail;
    private string? _lastError;
    private string? _firmware;
    private string? _deviceName;
    private string? _address;
    private DateTimeOffset? _connectedSince;
    private int _connects;

    // Live link. Only the loop task creates and tears these down.
    private volatile ISpeakerLink? _link;
    private volatile bool _linkSuspect;
    private volatile bool _linkLost;
    private long _suspectSince;
    private long _lastRxTicks;

    public SpeakerConnection(Action<string>? log = null) : this(new BluetoothTransport(), Timing.Normal, log) { }

    internal SpeakerConnection(ISpeakerTransport transport, Timing timing, Action<string>? log = null)
    {
        _transport = transport;
        _timing = timing;
        _log = log ?? (_ => { });
    }

    public event EventHandler? StateChanged;
    public event EventHandler<VolumeChange>? VolumeChanged;

    public SpeakerState State { get { lock (_gate) return _state; } }

    /// <summary>Last volume the speaker reported on the current link, or null.</summary>
    public VolumeLevel? Volume { get { lock (_gate) return _volume; } }

    /// <summary>Human-readable reason for the current state (last error), if any.</summary>
    public string? Detail { get { lock (_gate) return _detail; } }

    public string? ModelName { get; private set; }

    /// <summary>Sound mode and room tuning as the speaker last reported them, or null.</summary>
    public EdifierProtocol.SoundState? SoundMode { get { lock (_gate) return _sound; } }

    /// <summary>
    /// Switches Monitor / Music / Custom. Only possible once the speaker has reported its tuning,
    /// because the switch must echo those bytes unchanged. Coalesced: the latest request wins,
    /// and the packet is built when it is sent (see <see cref="SoundWrites"/>), so quick clicks
    /// end on the last one and a room-tuning change just before isn't undone.
    /// </summary>
    public bool RequestSoundMode(int mode)
    {
        if (SoundMode is null || mode < 0 || mode >= EdifierProtocol.SoundModeNames.Count
            || State != SpeakerState.Connected) return false;
        Interlocked.Exchange(ref _pendingMode, mode);
        Kick();
        return true;
    }

    /// <summary>
    /// Sets the room tuning. Coalesced like the EQ (only the latest request counts), and the
    /// packet is built when it is sent, from the speaker's latest bytes, so quick changes to two
    /// controls never undo each other.
    /// </summary>
    public bool RequestRoomTuning(EdifierProtocol.RoomTuning tuning)
    {
        var current = SoundMode;
        if (current is null || !tuning.IsValid || State != SpeakerState.Connected
            || !EdifierProtocol.TryDecodeRoomTuning(current, out _)) return false;
        Interlocked.Exchange(ref _pendingTuning, tuning);
        Kick();
        return true;
    }

    /// <summary>The custom EQ curve as the speaker last reported it, or null.</summary>
    public EdifierProtocol.EqCurve? Equalizer { get { lock (_gate) return _eq; } }

    /// <summary>
    /// Sets the custom EQ to these steps from flat, one per band of <see cref="Equalizer"/>.
    /// Only bands that differ are written; rapid calls are coalesced to the latest.
    /// </summary>
    public bool RequestEqualizer(int[] steps)
    {
        var current = Equalizer;
        if (current is null || steps.Length != current.Bands.Count || State != SpeakerState.Connected) return false;
        Interlocked.Exchange(ref _pendingEq, (int[])steps.Clone());
        Kick();
        return true;
    }

    /// <summary>
    /// Switches the custom EQ's base sound (0 = Monitor, 1 = Music). Coalesced with band writes so
    /// a base switch and a curve change never overwrite each other's slot byte; refuses when the
    /// speaker reported an unknown slot.
    /// </summary>
    public bool RequestEqualizerBase(byte baseMode)
    {
        var current = Equalizer;
        if (current is null || !EdifierProtocol.IsEqBaseMode(current.Slot)
            || !EdifierProtocol.IsEqBaseMode(baseMode) || State != SpeakerState.Connected) return false;
        Interlocked.Exchange(ref _pendingEqBase, baseMode);
        Kick();
        return true;
    }

    /// <summary>
    /// The speaker's power saving (standby after 15 minutes without sound) as it last reported
    /// it, or null before it has. Also null when the speaker's feature list says Bluetooth can't
    /// switch it (MR5BT): such a speaker may still answer 0xB1, with a 0 that means nothing.
    /// </summary>
    public bool? PowerSaving
    {
        get { lock (_gate) return _capabilities is { SupportsEnergySaving: false } ? null : _powerSaving; }
    }

    /// <summary>Switches power saving on or off, then reads it back.</summary>
    public bool RequestPowerSaving(bool on)
    {
        lock (_gate)
        {
            if (PowerSaving is null || _state != SpeakerState.Connected) return false;
            Enqueue(new(EdifierProtocol.SetPowerSaving(on)), ReadBack(EdifierProtocol.CmdGetPowerSaving));
        }
        return true;
    }

    /// <summary>
    /// Queues commands. Call it inside the same lock as the check that the speaker is connected:
    /// <see cref="ForgetSpeaker"/> clears the values under that lock and empties the queue after
    /// it, so nothing can slip in between and wait, unanswered, for the next link.
    /// </summary>
    private void Enqueue(params ReadOnlySpan<QueuedCommand> commands)
    {
        foreach (var command in commands) _outbox.Enqueue(command);
        Kick();
    }

    /// <summary>
    /// Connected, and some of what is read once per connection hasn't been answered yet but may
    /// still be: too early to say that the speaker doesn't have it.
    /// </summary>
    public bool StillAsking { get { lock (_gate) return _asking; } }

    /// <summary>
    /// Which features the speaker reported (0xD8), or null when it hasn't answered or the answer
    /// isn't understood. Null means "has none of them", never "might have them": the settings
    /// below are only asked for and written when the speaker itself reported the feature.
    /// </summary>
    public EdifierProtocol.DeviceCapabilities? Capabilities { get { lock (_gate) return _capabilities; } }
    public EdifierProtocol.PromptToneState? PromptTone { get { lock (_gate) return _promptTone; } }
    public EdifierProtocol.HdAudioCodecState? HdAudioCodec { get { lock (_gate) return _hdAudioCodec; } }
    public EdifierProtocol.AudioChannelState? AudioChannel { get { lock (_gate) return _audioChannel; } }
    public byte? AudioDecoding { get { lock (_gate) return _audioDecoding; } }
    public string? DeviceName { get { lock (_gate) return _deviceName; } }

    public bool RequestPromptTone(bool enabled)
    {
        lock (_gate)
        {
            if (_promptTone is not { } current || _capabilities is not { SupportsPromptTone: true }
                || _state != SpeakerState.Connected) return false;
            Enqueue(new(EdifierProtocol.SetPromptTone(current.Group, enabled)), ReadBack(EdifierProtocol.CmdGetPromptTone));
        }
        return true;
    }

    public bool RequestHdAudioCodec(byte mode)
    {
        lock (_gate)
        {
            if (_hdAudioCodec is not { } current || _capabilities is not { SupportsHdAudioCodec: true } caps
                || mode > 2 || _state != SpeakerState.Connected) return false;
            Enqueue(new(EdifierProtocol.SetHdAudioCodec(current.Group, mode)), ReadBack(EdifierProtocol.CmdGetHdAudioCodec));
            // What is decoded may follow from this setting.
            if (caps.SupportsHiRes) Enqueue(new QueuedCommand(EdifierProtocol.BuildCommand(EdifierProtocol.CmdGetAudioDecoding)));
        }
        return true;
    }

    public bool RequestAudioChannel(byte channel)
    {
        lock (_gate)
        {
            if (_audioChannel is not { } current || _capabilities is not { SupportsAudioChannel: true }
                || !EdifierProtocol.IsAudioChannel(channel) || _state != SpeakerState.Connected) return false;
            Enqueue(new(EdifierProtocol.SetAudioChannel(current.Group, channel)), ReadBack(EdifierProtocol.CmdGetAudioChannel));
        }
        return true;
    }

    /// <summary>
    /// Asks again what the speaker is decoding, if it reports that: it changes with what is
    /// played, so what was read on connecting may be old.
    /// </summary>
    public void RefreshAudioDecoding()
    {
        lock (_gate)
        {
            if (_capabilities is not { SupportsHiRes: true } || _state != SpeakerState.Connected) return;
            Enqueue(new QueuedCommand(EdifierProtocol.BuildCommand(EdifierProtocol.CmdGetAudioDecoding)));
        }
    }

    /// <summary>
    /// Sets the Bluetooth name. True only once the speaker has said it took it; false when it
    /// doesn't, can't, or the link goes first.
    /// </summary>
    public Task<bool> SetModelNameAsync(string name)
    {
        var packet = EdifierProtocol.SetModelName(name);
        lock (_gate)
        {
            if (_capabilities is not { SupportsBtNameSet: true } || _state != SpeakerState.Connected) return Task.FromResult(false);
            var answered = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            Enqueue(new(packet, answered), new(EdifierProtocol.BuildCommand(EdifierProtocol.CmdGetModelName)));
            return answered.Task;
        }
    }

    /// <summary>Drops commands meant for a link that's gone, and says they weren't answered.</summary>
    private void DropQueued()
    {
        while (_outbox.TryDequeue(out var stale)) stale.Answered?.TrySetResult(false);
    }

    /// <summary>Shown while the speakers are off because this app switched them off.</summary>
    public const string SwitchedOffHint =
        "Turned off. Turn the speakers on with their power button; the app reconnects by itself.";

    /// <summary>
    /// Switches the speakers off right away (not queued), for the power-off button and for
    /// "switch off when the PC sleeps", where Windows gives only a moment. True if it was sent.
    /// </summary>
    public async Task<bool> PowerOffAsync(TimeSpan timeout)
    {
        if (_link is not { } link || State != SpeakerState.Connected) return false;
        try
        {
            var status = await link.WriteAsync(EdifierProtocol.PowerOff(), CancellationToken.None)
                .WaitAsync(timeout).ConfigureAwait(false);
            _log($"Power off sent: {status}.");
            if (status != GattCommunicationStatus.Success) return false;
            // The speaker doesn't answer and the link goes; drop it now instead of waiting for
            // the silence timeout, and say why until the speakers are back.
            _switchedOff = true;
            Kick();
            return true;
        }
        catch (Exception ex)
        {
            _log($"Power off failed: {ex.Message}");
            return false;
        }
    }

    /// <summary>True from a successful power-off until the speaker is connected again.</summary>
    public bool SwitchedOff => _switchedOff;

    public bool IsRunning { get { lock (_gate) return _cts is not null; } }

    public SpeakerDiagnostics GetDiagnostics()
    {
        lock (_gate)
        {
            return new SpeakerDiagnostics(_state, ModelName, _deviceName, _firmware, _address,
                _connectedSince, _lastError, Math.Max(0, _connects - 1));
        }
    }

    public void Start()
    {
        lock (_gate)
        {
            if (_cts is not null) return;
            _cts = new CancellationTokenSource();
            var token = _cts.Token;
            var previous = _lastLoop;
            _loop = _lastLoop = Task.Run(async () =>
            {
                // A loop that is still shutting down (Connect switched off and on quickly) must
                // finish first: both use the same link fields.
                if (previous is not null)
                {
                    try { await previous.ConfigureAwait(false); }
                    catch { /* it logged its own failure */ }
                }
                await RunAsync(token).ConfigureAwait(false);
            });
        }
    }

    /// <summary>Drops the connection and stops reconnecting, so another client can connect.</summary>
    public async Task StopAsync()
    {
        CancellationTokenSource? cts;
        Task? loop;
        lock (_gate)
        {
            cts = _cts;
            loop = _loop;
            _cts = null;
            _loop = null;
        }
        if (cts is null) return;
        cts.Cancel();
        Kick();
        try
        {
            if (loop is not null) await loop.ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _log($"Stop: {ex.Message}");
        }
        cts.Dispose();
        // Started again while this one wound down: the new loop owns the state now.
        bool stillStopped;
        lock (_gate) stillStopped = _cts is null;
        if (stillStopped) SetState(SpeakerState.Stopped, null);
    }

    /// <summary>
    /// Asks the speaker to go to this level. Rapid calls (slider drags) are coalesced:
    /// only the latest value is sent.
    /// </summary>
    public void RequestVolume(int level)
    {
        var volume = Volume;
        var max = volume?.Max ?? EdifierProtocol.DefaultMaxVolume;
        Interlocked.Exchange(ref _pendingSet, VolumeRules.Clamp(level, volume?.Current ?? 0, max, VolumeLimit));
        Kick();
    }

    /// <summary>
    /// The level <see cref="RequestVolume"/> never raises the volume above, or null for no limit.
    /// The knob on the speaker is not limited.
    /// </summary>
    public int? VolumeLimit { get; set; }

    /// <summary>Shown when the speaker hasn't been found after a while.</summary>
    public const string NotFoundHint =
        "Not found yet. Are the speakers on? Only one device can control them at a time, so close EDIFIER ConneX on your phone.";

    private void SetHintIfStillSearching()
    {
        lock (_gate)
        {
            if (_state != SpeakerState.Searching || _detail is not null) return;
            _detail = NotFoundHint;
        }
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Retry straight away with a fresh back-off, e.g. after Windows wakes from sleep.
    /// A connection that looks fine is left alone; the silence check catches a dead one.
    /// </summary>
    public void Nudge()
    {
        if (_wake.CurrentCount == 0) _wake.Release();
        Kick();
    }

    public async ValueTask DisposeAsync() => await StopAsync().ConfigureAwait(false);

    private void Kick()
    {
        if (_kick.CurrentCount == 0) _kick.Release();
    }

    /// <summary>Shown while connections fail because Windows' Bluetooth adapter stopped answering.</summary>
    public const string AdapterHint =
        "Windows' Bluetooth adapter stopped responding. The app turns Bluetooth off and on to wake it; if it stays stuck, unplug the adapter and plug it back in.";

    private async Task RunAsync(CancellationToken ct)
    {
        var failures = 0;
        // Failed connections in a row to a speaker that was found each time: the adapter may be stuck.
        var stuckConnects = 0;
        var recovery = new AdapterRecovery(DateTimeOffset.Now);
        // Edifier devices without a known control service: how often each has answered so.
        var unsupported = new Dictionary<ulong, int>();
        // What to show while looking for the speaker.
        string? SearchDetail() => _switchedOff ? SwitchedOffHint
            : failures == 0 ? null
            : recovery.Suspect ? AdapterHint
            : Detail;
        while (!ct.IsCancellationRequested)
        {
            var found = false;
            var linked = false;
            try
            {
                SetState(SpeakerState.Searching, SearchDetail());
                ulong address;
                // After 15 s without finding it, say what to check.
                using (new Timer(_ => SetHintIfStillSearching(), null, TimeSpan.FromSeconds(15), Timeout.InfiniteTimeSpan))
                {
                    var ignored = unsupported.Where(u => u.Value >= UnsupportedBeforeIgnore).Select(u => u.Key).ToHashSet();
                    address = await _transport.FindAsync(ignored, ct).ConfigureAwait(false);
                }
                found = true;
                _log($"Found an Edifier control interface at {FormatAddress(address)}.");
                SetState(SpeakerState.Connecting, null);
                try
                {
                    await ConnectAsync(address, ct).ConfigureAwait(false);
                }
                catch (UnsupportedSpeakerException)
                {
                    // Some other Edifier BLE device, most likely: don't keep reconnecting to it. It
                    // did answer, so the adapter isn't the problem.
                    unsupported[address] = unsupported.GetValueOrDefault(address) + 1;
                    found = false;
                    throw;
                }
                unsupported.Remove(address);
                failures = 0;
                stuckConnects = 0;
                linked = true;
                _switchedOff = false;
                _wake.Wait(0); // a wake-up from before this connection is no longer needed
                lock (_gate)
                {
                    _connectedSince = DateTimeOffset.Now;
                    _connects++;
                    _address = FormatAddress(address);
                }
                SetState(SpeakerState.Connected, null);
                await PumpAsync(ct).ConfigureAwait(false);
                if (!ct.IsCancellationRequested) _log("Link lost; reconnecting.");
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                failures++;
                if (found && !linked) stuckConnects++;
                _log($"Connection attempt {failures} failed: {ex.Message}");
                lock (_gate)
                {
                    _detail = ex.Message;
                    _lastError = $"{DateTime.Now.ToString("T", System.Globalization.CultureInfo.CurrentCulture)} {ex.Message}";
                }
            }
            finally
            {
                ForgetSpeaker();
                // Say so now: closing the link and the wait below take seconds.
                if (!ct.IsCancellationRequested) SetState(SpeakerState.Searching, SearchDetail());
                await CloseLinkAsync().ConfigureAwait(false);
            }

            if (ct.IsCancellationRequested) break;
            if (linked)
            {
                recovery.LinkLost(DateTimeOffset.Now);
            }
            else if (stuckConnects >= AdapterRecovery.FailuresBeforeCheck
                     && await RecoverAdapterAsync(recovery, stuckConnects, ct).ConfigureAwait(false))
            {
                failures = 0;
                stuckConnects = 0;
            }
            var delay = _timing.RetryStep * Math.Clamp(failures, 1, 15);
            try
            {
                if (await _wake.WaitAsync(delay, ct).ConfigureAwait(false))
                {
                    _log("Woken up; retrying now.");
                    failures = 0;
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    /// <summary>
    /// Connections keep failing although the speaker is found each time. If Windows logged
    /// unanswered commands to its Bluetooth adapter meanwhile, the adapter is stuck: say so, and
    /// turn Bluetooth off and on to reset it (see <see cref="AdapterRecovery"/> for how often).
    /// True if Bluetooth was turned off and on.
    /// </summary>
    private async Task<bool> RecoverAdapterAsync(AdapterRecovery recovery, int stuckConnects, CancellationToken ct)
    {
        var now = DateTimeOffset.Now;
        if (recovery.MayCheck(now)) recovery.Checked(stuckConnects, BluetoothAdapter.TimeoutsSince(recovery.CountFrom));
        if (!recovery.Suspect) return false;
        SetState(SpeakerState.Searching, AdapterHint);
        if (!recovery.MayReset(now)) return false;
        // Flag first, then check for a stop: a StopAsync either sees the flag or stops the reset.
        Interlocked.Exchange(ref _resettingBluetooth, 1);
        if (ct.IsCancellationRequested)
        {
            Volatile.Write(ref _resettingBluetooth, 0);
            return false;
        }
        _log($"Windows' Bluetooth adapter left {recovery.Timeouts} command(s) unanswered since {recovery.CountFrom:HH:mm}; turning Bluetooth off and on.");
        try
        {
            var (done, outcome) = await BluetoothAdapter.ResetAsync().ConfigureAwait(false);
            _log($"Bluetooth off and on: {outcome}.");
            return done;
        }
        catch (Exception ex)
        {
            _log($"Bluetooth off and on failed: {ex.Message}");
            return false;
        }
        finally
        {
            // Turning off a stuck adapter logs timeouts of its own: count from after the reset.
            recovery.Tried(DateTimeOffset.Now);
            Volatile.Write(ref _resettingBluetooth, 0);
        }
    }

    private int _resettingBluetooth;

    /// <summary>
    /// The loop is turning Bluetooth off and on; it turns it back on before it stops, which can
    /// take tens of seconds. Read it after <see cref="StopAsync"/> has begun, to wait long enough.
    /// </summary>
    public bool ResettingBluetooth => Volatile.Read(ref _resettingBluetooth) != 0;

    private async Task ConnectAsync(ulong address, CancellationToken ct)
    {
        _linkLost = false;
        _linkSuspect = false;
        // A request made before this link existed is stale; don't apply it now.
        Interlocked.Exchange(ref _pendingSet, -1);
        DropQueued();
        lock (_gate)
        {
            _answered.Clear();
            _asking = true;
        }

        var link = _link = _transport.CreateLink();
        link.Received += OnReceived;
        link.StatusChanged += OnLinkStatusChanged;
        await link.OpenAsync(address, ct).ConfigureAwait(false);
        ModelName = link.ModelName;
        _log($"Connected to {ModelName} ({FormatAddress(address)}), write mode {link.WriteMode}.");
    }

    /// <summary>Runs while connected: listens, sends pending requests and asks now and then.</summary>
    private async Task PumpAsync(CancellationToken ct)
    {
        Interlocked.Exchange(ref _lastRxTicks, Environment.TickCount64);
        var nextPoll = 0L;
        var nextModePoll = 0L;
        var nextAsk = 0L;
        var asked = 0;
        var askedForFeatures = false;
        while (!ct.IsCancellationRequested)
        {
            if (_switchedOff)
            {
                _linkLost = true; // nothing to unsubscribe from: the speaker is off
                return;
            }
            if (_linkSuspect)
            {
                // Windows said "disconnected". Believe it only if it lasts.
                if (_link is { IsUp: true })
                {
                    _linkSuspect = false;
                    _log("Windows briefly reported the link as down; it is still up.");
                }
                else if (Environment.TickCount64 - Interlocked.Read(ref _suspectSince) > BlipGraceMs)
                {
                    _linkLost = true;
                    return;
                }
                else
                {
                    await _kick.WaitAsync(TimeSpan.FromMilliseconds(200), ct).ConfigureAwait(false);
                    continue;
                }
            }

            var wait = Math.Min(nextAsk, Math.Min(nextPoll, nextModePoll)) - Environment.TickCount64;
            if (wait > 0) await _kick.WaitAsync(TimeSpan.FromMilliseconds(wait), ct).ConfigureAwait(false);
            if (ct.IsCancellationRequested || _linkSuspect) continue;

            var target = Interlocked.Exchange(ref _pendingSet, -1);
            if (target >= 0)
            {
                Interlocked.Exchange(ref _lastSetAt, Environment.TickCount64);
                await WriteAsync(EdifierProtocol.SetVolume(target, Volume?.Max ?? EdifierProtocol.DefaultMaxVolume), ct)
                    .ConfigureAwait(false);
                // The speaker pushes its new level after a set; poll again soon regardless.
                nextPoll = Environment.TickCount64 + 250;
                continue;
            }

            // One command at a time, each after the speaker has answered the previous one.
            while (_outbox.TryDequeue(out var queued))
            {
                var answered = false;
                try
                {
                    answered = await WriteAndWaitAsync(queued.Packet, ct).ConfigureAwait(false);
                    // Reading a setting back is harmless, so a lost reply gets a second chance.
                    if (!answered && queued.ReadBack) await WriteAndWaitAsync(queued.Packet, ct).ConfigureAwait(false);
                }
                finally
                {
                    queued.Answered?.TrySetResult(answered); // also when the link goes meanwhile
                }
                if (queued.ReadBack) StateChanged?.Invoke(this, EventArgs.Empty);
                nextModePoll = Environment.TickCount64 + 400; // read the result back soon
            }

            // Room tuning, then the sound mode: each packet built from the speaker's latest bytes
            // as it is sent, so the two can't undo each other (see SoundWrites).
            var pendingMode = Volatile.Read(ref _pendingMode);
            var pendingTuning = Volatile.Read(ref _pendingTuning);
            if (pendingMode >= 0 || pendingTuning is not null)
            {
                var packet = SoundWrites.Next(SoundMode, pendingMode >= 0 ? pendingMode : null, pendingTuning, out var forTuning);
                if (packet is null)
                {
                    // Nothing left to change (or nothing that can be): both requests are done.
                    Interlocked.CompareExchange(ref _pendingMode, -1, pendingMode);
                    Interlocked.CompareExchange(ref _pendingTuning, null, pendingTuning);
                    continue;
                }
                if (forTuning) Interlocked.CompareExchange(ref _pendingTuning, null, pendingTuning);
                else Interlocked.CompareExchange(ref _pendingMode, -1, pendingMode);
                if (await WriteAndWaitAsync(packet, ct).ConfigureAwait(false))
                {
                    NoteSoundModeWritten(packet);
                    if (forTuning && pendingTuning is { } tuning)
                        _log($"Room tuning set: {tuning.LowCutHz} Hz, {tuning.SlopeDbPerOctave} dB/oct, space {(tuning.Space == 0 ? "0" : $"-{tuning.Space}")} dB, desktop {(tuning.Desktop ? "on" : "off")}.");
                }
                else
                {
                    _log(forTuning ? "Room tuning: not confirmed." : "Sound mode: not confirmed.");
                    Enqueue(ReadBack(EdifierProtocol.CmdGetSoundMode));
                }
                nextModePoll = Environment.TickCount64 + 400; // read the result back soon
                continue;
            }

            var pendingEqBase = Interlocked.Exchange(ref _pendingEqBase, -1);
            var pendingEq = Interlocked.Exchange(ref _pendingEq, null);
            if (pendingEqBase >= 0 || pendingEq is not null)
            {
                await WriteEqualizerAsync(pendingEq, pendingEqBase, ct).ConfigureAwait(false);
                continue;
            }

            // What is read once per connection, and again what got no answer (see AskAgainTimes).
            if (Environment.TickCount64 >= nextAsk)
            {
                var unanswered = Unanswered();
                if (unanswered.Count == 0 || asked > AskAgainTimes)
                {
                    nextAsk = long.MaxValue;
                    if (unanswered.Count > 0) _log($"No answer to {string.Join(", ", unanswered.Select(q => $"0x{q:X2}"))}.");
                    lock (_gate) _asking = false;
                    StateChanged?.Invoke(this, EventArgs.Empty);
                }
                else
                {
                    asked++;
                    foreach (var query in unanswered)
                        await WriteAsync(EdifierProtocol.BuildCommand(query), ct).ConfigureAwait(false);
                    nextAsk = Environment.TickCount64 + (long)_timing.AskAgain.TotalMilliseconds;
                }
            }

            // Once the speaker has said which features it has (its 0xD8 reply wakes this loop), ask
            // for those and no others. Nothing waits for that reply: a speaker that doesn't answer
            // it is simply never asked.
            if (!askedForFeatures && Capabilities is { } caps)
            {
                askedForFeatures = true;
                foreach (var query in EdifierProtocol.FeatureQueries(caps))
                    await WriteAsync(EdifierProtocol.BuildCommand(query), ct).ConfigureAwait(false);
                // Their own turns, also when 0xD8 itself was answered late.
                asked = 1;
                lock (_gate) _asking = true;
                nextAsk = Environment.TickCount64 + (long)_timing.AskAgain.TotalMilliseconds;
            }

            // The speaker pushes mode changes; this only catches a missed one.
            if (Environment.TickCount64 >= nextModePoll)
            {
                await WriteAsync(EdifierProtocol.BuildCommand(EdifierProtocol.CmdGetSoundMode), ct).ConfigureAwait(false);
                nextModePoll = Environment.TickCount64 + (long)ModeInterval.TotalMilliseconds;
            }

            if (Environment.TickCount64 >= nextPoll)
            {
                await WriteAsync(EdifierProtocol.GetVolume(), ct).ConfigureAwait(false);
                nextPoll = Environment.TickCount64 + (long)KeepAliveInterval.TotalMilliseconds;
            }

            if (Environment.TickCount64 - Interlocked.Read(ref _lastRxTicks) > SilenceTimeout.TotalMilliseconds)
                throw new TimeoutException("The speaker stopped answering.");
        }
    }

    /// <summary>What is read once per connection, for the features this speaker has, and has no answer yet.</summary>
    private List<byte> Unanswered()
    {
        lock (_gate)
        {
            return EdifierProtocol.ConnectQueries.Concat(EdifierProtocol.FeatureQueries(_capabilities))
                .Where(q => !_answered.Contains(q)).ToList();
        }
    }

    /// <summary>
    /// Writes the bands (and/or base sound byte) that differ from the current curve, one at a time
    /// (each waits for the speaker's ack), then reads the curve back.
    /// </summary>
    private async Task WriteEqualizerAsync(int[]? steps, int baseMode, CancellationToken ct)
    {
        var current = Equalizer;
        if (current is null) return;
        var targetSlot = baseMode >= 0 && EdifierProtocol.IsEqBaseMode((byte)baseMode) && EdifierProtocol.IsEqBaseMode(current.Slot)
            ? (byte)baseMode
            : current.Slot;
        var slotChanged = targetSlot != current.Slot;
        if (steps is null && !slotChanged) return;

        var written = 0;
        var stopped = false;
        var count = steps?.Length ?? 1; // a base-only switch rewrites band 0
        for (var band = 0; band < count; band++)
        {
            current = Equalizer;
            if (current is null || band >= current.Bands.Count) return;
            var gain = steps is not null
                ? Math.Clamp(current.Flat + steps[band], 0, EdifierProtocol.EqCurve.MaxGain)
                : current.Bands[band].Gain;
            var needSlot = current.Slot != targetSlot;
            if (current.Bands[band].Gain == gain && !needSlot) continue;
            var packet = EdifierProtocol.SetEqBand(needSlot ? current.WithSlot(targetSlot) : current, band, gain);
            if (!await WriteAndWaitAsync(packet, ct).ConfigureAwait(false))
            {
                _log($"EQ: {current.Bands[band].Frequency} Hz not confirmed.");
                stopped = true;
                break;
            }
            written++;
            // Keep our copy current, so the next request echoes the new slot and compares against what the speaker has.
            lock (_gate) _eq = _eq?.WithSlot(targetSlot).WithGain(band, gain);
        }
        if (written > 0)
        {
            _log(steps is null
                ? $"EQ base: {EdifierProtocol.SoundModeNames[targetSlot]}."
                : slotChanged
                    ? $"EQ: base {EdifierProtocol.SoundModeNames[targetSlot]}, {written} band(s) set."
                    : $"EQ: {written} band(s) set.");
        }
        // Also after a stop: a band or the base may have changed and only its reply got lost.
        if (written > 0 || stopped) Enqueue(ReadBack(EdifierProtocol.CmdGetEq));
    }

    /// <summary>
    /// After an acked sound-mode write (mode switch or room tuning), keep our copy as written
    /// until the speaker's push arrives, so the next write starts from it and doesn't undo it.
    /// </summary>
    private void NoteSoundModeWritten(byte[] packet)
    {
        if (packet.Length != 13 || packet[2] != EdifierProtocol.CmdSetSoundMode) return;
        var written = new EdifierProtocol.SoundState(packet[5], packet[6..12]);
        lock (_gate) _sound = written;
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Writes a command and waits (up to 1.5 s) for the speaker's reply to it. False when none
    /// comes, or when it says the speaker didn't take the command.
    /// </summary>
    private async Task<bool> WriteAndWaitAsync(byte[] packet, CancellationToken ct)
    {
        var waiter = new TaskCompletionSource<byte[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_gate)
        {
            _replyCommand = packet[2];
            _replyWaiter = waiter;
        }
        try
        {
            await WriteAsync(packet, ct).ConfigureAwait(false);
            var reply = await waiter.Task.WaitAsync(_timing.Reply, ct).ConfigureAwait(false);
            return !EdifierProtocol.IsRefusal(packet[2], reply);
        }
        catch (TimeoutException)
        {
            return false;
        }
        finally
        {
            lock (_gate)
            {
                if (_replyWaiter == waiter) _replyWaiter = null;
            }
        }
    }

    /// <summary>
    /// A write that never completes would hold the loop, and the silence check behind it, so a
    /// dead link could stay "Connected": give up after this long and reconnect.
    /// </summary>
    private static readonly TimeSpan WriteTimeout = TimeSpan.FromSeconds(5);

    private async Task WriteAsync(byte[] packet, CancellationToken ct)
    {
        GattCommunicationStatus status;
        try
        {
            status = await _link!.WriteAsync(packet, ct).WaitAsync(WriteTimeout, ct).ConfigureAwait(false);
        }
        catch (TimeoutException)
        {
            // Not a TimeoutException: WriteAndWaitAsync reads that as "no reply" and carries on.
            throw new IOException($"Write to speaker failed (no result in {WriteTimeout.TotalSeconds:0} s).");
        }
        if (status != GattCommunicationStatus.Success)
            throw new IOException($"Write to speaker failed ({status}).");
    }

    private void OnReceived(byte[] data)
    {
        Interlocked.Exchange(ref _lastRxTicks, Environment.TickCount64);
        foreach (var frame in EdifierProtocol.ParseFrames(data))
        {
            Handle(frame);
            // After the value is stored: whoever waits for the reply reads it next.
            TaskCompletionSource<byte[]>? waiter = null;
            lock (_gate)
            {
                if (!frame.ChecksumOk) continue;
                _answered.Add(frame.Command);
                if (_replyWaiter is not null && frame.Command == _replyCommand) waiter = _replyWaiter;
            }
            waiter?.TrySetResult(frame.Payload);
        }
    }

    private void Handle(Frame frame)
    {
        if (EdifierProtocol.TryDecodeVolume(frame, out var level))
        {
            VolumeLevel? previous;
            lock (_gate)
            {
                previous = _volume;
                _volume = level;
            }
            if (previous == level) return;
            var ownEcho = Environment.TickCount64 - Interlocked.Read(ref _lastSetAt) < OwnChangeWindowMs;
            VolumeChanged?.Invoke(this, new VolumeChange(level,
                FromSpeaker: previous is not null && !ownEcho,
                IsFirstReading: previous is null));
        }
        else if (EdifierProtocol.TryDecodeSoundMode(frame, out var sound))
        {
            bool changed;
            lock (_gate)
            {
                changed = _sound is null || !_sound.Equals(sound);
                _sound = sound;
            }
            if (changed) StateChanged?.Invoke(this, EventArgs.Empty);
        }
        else if (EdifierProtocol.TryDecodeEq(frame, out var eq))
        {
            bool changed;
            lock (_gate)
            {
                changed = _eq is null || !_eq.Equals(eq);
                _eq = eq;
            }
            if (changed) StateChanged?.Invoke(this, EventArgs.Empty);
        }
        else if (EdifierProtocol.TryDecodePowerSaving(frame, out var powerSaving))
        {
            bool changed;
            lock (_gate)
            {
                changed = _powerSaving != powerSaving;
                _powerSaving = powerSaving;
            }
            if (changed)
            {
                _log($"Power saving: {(powerSaving ? "on" : "off")}.");
                StateChanged?.Invoke(this, EventArgs.Empty);
            }
        }
        else if (EdifierProtocol.TryDecodeFirmware(frame, out var firmware))
        {
            lock (_gate) _firmware = firmware;
            StateChanged?.Invoke(this, EventArgs.Empty);
        }
        else if (EdifierProtocol.TryDecodeModelName(frame, out var name))
        {
            lock (_gate) _deviceName = name;
            StateChanged?.Invoke(this, EventArgs.Empty);
        }
        else if (EdifierProtocol.TryDecodeCapabilities(frame, out var caps))
        {
            lock (_gate) _capabilities = caps;
            Kick(); // the loop asks for the features just reported
            StateChanged?.Invoke(this, EventArgs.Empty);
        }
        else if (EdifierProtocol.TryDecodePromptTone(frame, out var promptTone))
        {
            bool changed;
            lock (_gate)
            {
                changed = _promptTone != promptTone;
                _promptTone = promptTone;
            }
            if (changed) StateChanged?.Invoke(this, EventArgs.Empty);
        }
        else if (EdifierProtocol.TryDecodeHdAudioCodec(frame, out var codec))
        {
            bool changed;
            lock (_gate)
            {
                changed = _hdAudioCodec != codec;
                _hdAudioCodec = codec;
            }
            if (changed) StateChanged?.Invoke(this, EventArgs.Empty);
        }
        else if (EdifierProtocol.TryDecodeAudioChannel(frame, out var channel))
        {
            bool changed;
            lock (_gate)
            {
                changed = _audioChannel != channel;
                _audioChannel = channel;
            }
            if (changed) StateChanged?.Invoke(this, EventArgs.Empty);
        }
        else if (EdifierProtocol.TryDecodeAudioDecoding(frame, out var decoding))
        {
            bool changed;
            lock (_gate)
            {
                changed = _audioDecoding != decoding;
                _audioDecoding = decoding;
            }
            if (changed) StateChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnLinkStatusChanged(bool up)
    {
        if (!up) Interlocked.Exchange(ref _suspectSince, Environment.TickCount64);
        _linkSuspect = !up;
        Kick();
    }

    /// <summary>The link is gone: drop what the speaker reported and what was waiting to be sent.</summary>
    private void ForgetSpeaker()
    {
        // First of all, so a last message can't bring a value back.
        if (_link is { } link)
        {
            link.Received -= OnReceived;
            link.StatusChanged -= OnLinkStatusChanged;
        }
        Interlocked.Exchange(ref _pendingSet, -1);
        Interlocked.Exchange(ref _pendingEq, null);
        Interlocked.Exchange(ref _pendingEqBase, -1);
        Interlocked.Exchange(ref _pendingTuning, null);
        Interlocked.Exchange(ref _pendingMode, -1);
        lock (_gate)
        {
            _volume = null;
            _sound = null;
            _eq = null;
            _powerSaving = null;
            _capabilities = null;
            _promptTone = null;
            _hdAudioCodec = null;
            _audioChannel = null;
            _audioDecoding = null;
            _replyWaiter = null;
            _connectedSince = null;
            _asking = false;
        }
        // After the values: from here on nothing more is queued (see Enqueue).
        DropQueued();
    }

    private async Task CloseLinkAsync()
    {
        if (_link is not { } link) return;
        await link.CloseAsync(_linkLost).ConfigureAwait(false);
        _link = null;
    }

    private void SetState(SpeakerState state, string? detail)
    {
        bool changed;
        lock (_gate)
        {
            changed = _state != state || _detail != detail;
            _state = state;
            _detail = detail;
        }
        if (changed) StateChanged?.Invoke(this, EventArgs.Empty);
    }

    private static string FormatAddress(ulong address) =>
        string.Join(":", Enumerable.Range(0, 6).Select(i => ((address >> (8 * (5 - i))) & 0xFF).ToString("X2")));
}

/// <summary>The device answered but has none of the known MR control services.</summary>
public sealed class UnsupportedSpeakerException(string message) : Exception(message);
