using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.Advertisement;
using Windows.Devices.Bluetooth.GenericAttributeProfile;

namespace EdifierMrVolume.Core;

/// <summary>
/// The Bluetooth side of <see cref="SpeakerConnection"/>: finding a speaker and opening links to
/// it. Behind an interface so the tests can put a simulated speaker in its place.
/// </summary>
internal interface ISpeakerTransport
{
    /// <summary>Waits for the advertisement of a speaker that isn't in <paramref name="ignored"/>.</summary>
    Task<ulong> FindAsync(IReadOnlySet<ulong> ignored, CancellationToken ct);

    /// <summary>A link that isn't open yet.</summary>
    ISpeakerLink CreateLink();
}

/// <summary>One control link to one speaker: opened once, closed once.</summary>
internal interface ISpeakerLink
{
    /// <summary>One notification from the speaker, on a background thread.</summary>
    event Action<byte[]>? Received;

    /// <summary>Windows says the link went down (false) or is up (true).</summary>
    event Action<bool>? StatusChanged;

    bool IsUp { get; }
    string? ModelName { get; }
    string WriteMode { get; }

    /// <summary>Opens the link and subscribes to the speaker's notifications, or throws.</summary>
    Task OpenAsync(ulong address, CancellationToken ct);

    Task<GattCommunicationStatus> WriteAsync(byte[] packet, CancellationToken ct);

    /// <summary>
    /// Lets go of the speaker, also after an <see cref="OpenAsync"/> that failed halfway.
    /// <paramref name="lost"/>: the link is gone already, so there is nothing to unsubscribe from.
    /// </summary>
    Task CloseAsync(bool lost);
}

/// <summary>The real thing: Windows' Bluetooth LE.</summary>
internal sealed class BluetoothTransport : ISpeakerTransport
{
    public ISpeakerLink CreateLink() => new BluetoothSpeakerLink();

    public async Task<ulong> FindAsync(IReadOnlySet<ulong> ignored, CancellationToken ct)
    {
        var found = new TaskCompletionSource<ulong>(TaskCreationOptions.RunContinuationsAsynchronously);
        // One of each for the whole search: it can last for days.
        var active = CreateWatcher(BluetoothLEScanningMode.Active);
        var passive = CreateWatcher(BluetoothLEScanningMode.Passive);
        foreach (var (mode, length) in ScanPlan.Steps())
        {
            var watcher = mode == BluetoothLEScanningMode.Active ? active : passive;
            watcher.Start();
            try
            {
                return await found.Task.WaitAsync(length, ct).ConfigureAwait(false);
            }
            catch (TimeoutException)
            {
                // Not found in this step: on to the next.
            }
            finally
            {
                watcher.Stop();
            }
        }
        throw new InvalidOperationException("The scan plan ended."); // it never does

        BluetoothLEAdvertisementWatcher CreateWatcher(BluetoothLEScanningMode mode)
        {
            var watcher = new BluetoothLEAdvertisementWatcher { ScanningMode = mode };
            watcher.Received += (_, args) =>
            {
                if (ignored.Contains(args.BluetoothAddress)) return;
                var adv = args.Advertisement;
                if (EdifierProtocol.IsControlAdvertisement(
                        adv.ServiceUuids, adv.LocalName, adv.ManufacturerData.Select(m => m.CompanyId)))
                {
                    found.TrySetResult(args.BluetoothAddress);
                }
            };
            watcher.Stopped += (_, args) =>
            {
                if (args.Error != BluetoothError.Success)
                {
                    found.TrySetException(new InvalidOperationException(args.Error == BluetoothError.RadioNotAvailable
                        ? "Bluetooth is off or no adapter is available."
                        : $"Bluetooth scan stopped ({args.Error})."));
                }
            };
            return watcher;
        }
    }
}

/// <summary>
/// How to scan while the speaker isn't found, which can last for days when it is switched off.
/// Active scanning asks every device nearby for more data and "will cause greater power drain"
/// (Bluetooth LE advertisements, Microsoft Learn), so it is used at first and then only now and
/// then; passive scanning just listens. An MR4.5 is found as fast either way (2027-01-01: 6 of 6
/// each), since its search UUID is in what it sends unasked. Not known for the other models, and
/// its name isn't in there, hence the active steps.
/// </summary>
internal static class ScanPlan
{
    public static readonly TimeSpan ActiveAtFirst = TimeSpan.FromSeconds(30);
    public static readonly TimeSpan Passive = TimeSpan.FromSeconds(55);
    public static readonly TimeSpan ActiveAgain = TimeSpan.FromSeconds(5);

    /// <summary>The steps of one search, without an end.</summary>
    public static IEnumerable<(BluetoothLEScanningMode Mode, TimeSpan Length)> Steps()
    {
        yield return (BluetoothLEScanningMode.Active, ActiveAtFirst);
        while (true)
        {
            yield return (BluetoothLEScanningMode.Passive, Passive);
            yield return (BluetoothLEScanningMode.Active, ActiveAgain);
        }
    }
}

internal sealed class BluetoothSpeakerLink : ISpeakerLink
{
    /// <summary>
    /// How long one Windows call may take while connecting. Some drivers never finish one, which
    /// would leave the app on "Connecting" for good. Long, because slow isn't stuck: in a log of
    /// six weeks two good connections took 58 s, the other 154 at most 7 s.
    /// </summary>
    internal static readonly TimeSpan StepTimeout = TimeSpan.FromSeconds(60);

    private BluetoothLEDevice? _device;
    private GattSession? _session;
    private GattDeviceService? _service;
    private GattCharacteristic? _notify;
    private GattCharacteristic? _write;
    private GattWriteOption _writeOption;

    public event Action<byte[]>? Received;
    public event Action<bool>? StatusChanged;

    public bool IsUp => _device?.ConnectionStatus == BluetoothConnectionStatus.Connected;
    public string? ModelName { get; private set; }
    public string WriteMode => _writeOption.ToString();

    public async Task OpenAsync(ulong address, CancellationToken ct)
    {
        _device = await StepAsync(t => BluetoothLEDevice.FromBluetoothAddressAsync(address).AsTask(t),
                "opening the speaker", d => d?.Dispose(), ct).ConfigureAwait(false)
            ?? throw new InvalidOperationException("Windows could not open the speaker.");
        _device.ConnectionStatusChanged += OnConnectionStatusChanged;

        // Keep the link up while we hold it, instead of letting Windows drop idle connections.
        var id = _device.BluetoothDeviceId;
        _session = await StepAsync(t => GattSession.FromDeviceIdAsync(id).AsTask(t),
            "opening a session", s => s?.Dispose(), ct).ConfigureAwait(false);
        _session.MaintainConnection = true;

        // One lookup, then pick the first service that belongs to a known model.
        var device = _device;
        var services = await StepAsync(t => device.GetGattServicesAsync(BluetoothCacheMode.Uncached).AsTask(t),
            "reading the services", DisposeServices, ct).ConfigureAwait(false);
        if (services.Status == GattCommunicationStatus.Unreachable)
            throw new InvalidOperationException("The speaker is out of reach, or another device holds its control link.");
        if (services.Status != GattCommunicationStatus.Success)
            throw new InvalidOperationException($"Could not read the speaker's services ({services.Status}).");
        foreach (var service in services.Services)
        {
            if (_service is null && EdifierProtocol.ModelForService(service.Uuid) is { } model)
            {
                _service = service;
                ModelName = model.Name;
            }
            else
            {
                service.Dispose();
            }
        }
        if (_service is null) throw new UnsupportedSpeakerException("This Edifier device has no supported MR control service.");

        _notify = await GetCharacteristicAsync(_service, EdifierProtocol.NotifyCharacteristic, ct).ConfigureAwait(false);
        _write = await GetCharacteristicAsync(_service, EdifierProtocol.WriteCharacteristic, ct).ConfigureAwait(false);
        _writeOption = _write.CharacteristicProperties.HasFlag(GattCharacteristicProperties.WriteWithoutResponse)
            ? GattWriteOption.WriteWithoutResponse
            : GattWriteOption.WriteWithResponse;

        _notify.ValueChanged += OnNotification;
        var notify = _notify;
        var subscribed = await StepAsync(t => notify.WriteClientCharacteristicConfigurationDescriptorAsync(
                GattClientCharacteristicConfigurationDescriptorValue.Notify).AsTask(t),
            "subscribing to updates", null, ct).ConfigureAwait(false);
        if (subscribed != GattCommunicationStatus.Success)
            throw new InvalidOperationException($"Could not subscribe to speaker updates ({subscribed}).");
    }

    public Task<GattCommunicationStatus> WriteAsync(byte[] packet, CancellationToken ct) =>
        _write!.WriteValueAsync(packet.AsBuffer(), _writeOption).AsTask(ct);

    public async Task CloseAsync(bool lost)
    {
        if (_notify is { } notify)
        {
            notify.ValueChanged -= OnNotification;
            if (!lost)
            {
                try
                {
                    await notify.WriteClientCharacteristicConfigurationDescriptorAsync(
                            GattClientCharacteristicConfigurationDescriptorValue.None)
                        .AsTask().WaitAsync(TimeSpan.FromSeconds(2)).ConfigureAwait(false);
                }
                catch
                {
                    // Best effort; the link is going away anyway.
                }
            }
        }
        if (_device is not null) _device.ConnectionStatusChanged -= OnConnectionStatusChanged;
        _service?.Dispose();
        if (_session is not null)
        {
            _session.MaintainConnection = false;
            _session.Dispose();
        }
        _device?.Dispose();
        _notify = null;
        _write = null;
        _service = null;
        _session = null;
        _device = null;
    }

    private static async Task<GattCharacteristic> GetCharacteristicAsync(GattDeviceService service, Guid uuid, CancellationToken ct)
    {
        var result = await StepAsync(t => service.GetCharacteristicsForUuidAsync(uuid, BluetoothCacheMode.Uncached).AsTask(t),
            "reading a characteristic", null, ct).ConfigureAwait(false);
        if (result.Status != GattCommunicationStatus.Success || result.Characteristics.Count == 0)
            throw new InvalidOperationException($"Control characteristic {uuid} not available ({result.Status}).");
        return result.Characteristics[0];
    }

    private static void DisposeServices(GattDeviceServicesResult result)
    {
        foreach (var service in result.Services) service.Dispose();
    }

    private void OnNotification(GattCharacteristic sender, GattValueChangedEventArgs args) =>
        Received?.Invoke(args.CharacteristicValue.ToArray());

    private void OnConnectionStatusChanged(BluetoothLEDevice sender, object args) =>
        StatusChanged?.Invoke(sender.ConnectionStatus == BluetoothConnectionStatus.Connected);

    private static Task<T> StepAsync<T>(Func<CancellationToken, Task<T>> start, string what, Action<T>? discard, CancellationToken ct) =>
        GiveUpAfterAsync(start, StepTimeout, what, discard, ct);

    /// <summary>
    /// Runs one Windows call with a time limit. A call that takes too long is cancelled and
    /// counts as a failed attempt; if its result still comes, <paramref name="discard"/> lets go
    /// of it, so it can't keep the speaker's one control link occupied.
    /// </summary>
    internal static async Task<T> GiveUpAfterAsync<T>(Func<CancellationToken, Task<T>> start, TimeSpan limit, string what,
        Action<T>? discard, CancellationToken ct)
    {
        using var giveUp = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var step = start(giveUp.Token);
        try
        {
            return await step.WaitAsync(limit, ct).ConfigureAwait(false);
        }
        catch (Exception ex) when (!step.IsCompleted)
        {
            _ = step.ContinueWith(late =>
            {
                if (late.IsCompletedSuccessfully) discard?.Invoke(late.Result);
                else _ = late.Exception; // seen, so it isn't reported as unobserved
            }, CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
            giveUp.Cancel();
            if (ex is TimeoutException)
                throw new IOException($"Windows did not finish {what} in {limit.TotalSeconds:0} s.");
            throw;
        }
    }
}
