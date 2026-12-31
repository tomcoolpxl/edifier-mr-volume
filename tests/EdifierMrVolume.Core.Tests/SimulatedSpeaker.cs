using Windows.Devices.Bluetooth.GenericAttributeProfile;

namespace EdifierMrVolume.Core.Tests;

/// <summary>
/// A speaker without Bluetooth: answers as the MR4.5 did when its replies were read on 2026-11-15
/// and 2026-12-30, and can lose or refuse what a test tells it to.
/// </summary>
internal sealed class SimulatedSpeaker : ISpeakerTransport
{
    public const ulong Address = 0x112233445566;

    private readonly Lock _gate = new();
    private readonly List<byte> _received = [];
    private readonly Dictionary<byte, byte[]> _values = new()
    {
        [EdifierProtocol.CmdGetVolume] = [30, 3],
        [EdifierProtocol.CmdGetCapabilities] = Convert.FromHexString("0000010501010000000001010A1E010000200002042041910004000002"),
        [EdifierProtocol.CmdGetFirmware] = [1, 0, 0],
        [EdifierProtocol.CmdGetModelName] = "EDIFIER MR4.5"u8.ToArray(),
        [EdifierProtocol.CmdGetEq] = Convert.FromHexString("0C0901" + "00003E09" + "01007D05" + "0200FA06" + "0301F408" + "0403E806" + "0507D006" + "060FA006" + "071F4006" + "083E8006"),
        [EdifierProtocol.CmdGetPowerSaving] = [0],
        [EdifierProtocol.CmdGetSoundMode] = Convert.FromHexString("0202001E030001"),
        [EdifierProtocol.CmdGetPromptTone] = [2, 1],
        [EdifierProtocol.CmdGetHdAudioCodec] = [0x0F, 1],
        [EdifierProtocol.CmdGetAudioChannel] = [4, 1],
        [EdifierProtocol.CmdGetAudioDecoding] = [5],
    };

    private Link? _open;

    /// <summary>How many of the next replies to a command get lost.</summary>
    public Dictionary<byte, int> Lose { get; } = [];

    /// <summary>Commands that write a setting and are answered with this, without being carried out.</summary>
    public Dictionary<byte, byte[]> Refuse { get; } = [];

    /// <summary>Addresses that advertise, in this order, unless ignored.</summary>
    public List<ulong> Advertising { get; } = [Address];

    /// <summary>Addresses without a known control service.</summary>
    public HashSet<ulong> Unsupported { get; } = [];

    /// <summary>The link drops after this many more equalizer bands; -1 for never.</summary>
    public int DropAfterBands { get; set; } = -1;

    /// <summary>Answer 0x92 with the 2-byte [group, mode] echo, as the MR5BT does before restarting Bluetooth.</summary>
    public bool EchoLdacOnSet { get; set; }

    /// <summary>Report the features of an MR5BT: all but power saving, though 0xB1 is still answered.</summary>
    public void ReportMr5btFeatures() =>
        _values[EdifierProtocol.CmdGetCapabilities] = Convert.FromHexString("0000010501010100000001010A1E010000200002042041900004");

    public List<ulong> Opened { get; } = [];

    public int Asked(byte command)
    {
        lock (_gate) return _received.Count(c => c == command);
    }

    public void DropLink() => _open?.Drop();

    public async Task<ulong> FindAsync(IReadOnlySet<ulong> ignored, CancellationToken ct)
    {
        while (true)
        {
            if (Advertising.Where(a => !ignored.Contains(a)).Cast<ulong?>().FirstOrDefault() is { } found) return found;
            await Task.Delay(10, ct);
        }
    }

    public ISpeakerLink CreateLink() => new Link(this);

    private void Answer(Link link, byte[] packet)
    {
        var command = packet[2];
        var payload = packet[5..^1];
        byte[]? reply;
        lock (_gate)
        {
            _received.Add(command);
            if (Refuse.TryGetValue(command, out var refusal)) reply = refusal;
            else if (_values.TryGetValue(command, out var value)) reply = value;
            else reply = Write(command, payload);
            if (Lose.TryGetValue(command, out var left) && left > 0)
            {
                Lose[command] = left - 1;
                reply = null;
            }
            if (command == EdifierProtocol.CmdSetEqBand && DropAfterBands > 0 && --DropAfterBands == 0)
            {
                DropAfterBands = -1;
                link.Drop();
                return;
            }
        }
        if (reply is not null) link.Send(Reply(command, reply));
    }

    /// <summary>Carries out a write; the reply is what an MR4.5 answers.</summary>
    private byte[]? Write(byte command, byte[] payload)
    {
        switch (command)
        {
            case EdifierProtocol.CmdSetEqBand:
                _values[EdifierProtocol.CmdGetEq][2] = payload[0];
                _values[EdifierProtocol.CmdGetEq][3 + 4 * payload[1] + 3] = payload[4];
                return [1];
            case EdifierProtocol.CmdSetSoundMode:
                _values[EdifierProtocol.CmdGetSoundMode] = payload;
                return [1];
            case EdifierProtocol.CmdSetModelName:
                _values[EdifierProtocol.CmdGetModelName] = payload;
                return [1];
            case EdifierProtocol.CmdSetHdAudioCodec:
                _values[EdifierProtocol.CmdGetHdAudioCodec] = payload;
                return EchoLdacOnSet ? payload : [1];
            case EdifierProtocol.CmdSetAudioChannel:
                _values[EdifierProtocol.CmdGetAudioChannel] = payload;
                return [1];
            default:
                return null;
        }
    }

    private static byte[] Reply(byte command, byte[] payload)
    {
        byte[] frame = [0xBB, 0xEC, command, (byte)(payload.Length >> 8), (byte)payload.Length, .. payload];
        return [.. frame, (byte)frame.Sum(b => b)];
    }

    private sealed class Link(SimulatedSpeaker speaker) : ISpeakerLink
    {
        public event Action<byte[]>? Received;
        public event Action<bool>? StatusChanged;

        public bool IsUp { get; private set; }
        public string? ModelName { get; private set; }
        public string WriteMode => "simulated";

        public Task OpenAsync(ulong address, CancellationToken ct)
        {
            speaker.Opened.Add(address);
            if (speaker.Unsupported.Contains(address)) throw new UnsupportedSpeakerException("No known service.");
            ModelName = "MR4.5";
            IsUp = true;
            speaker._open = this;
            return Task.CompletedTask;
        }

        public Task<GattCommunicationStatus> WriteAsync(byte[] packet, CancellationToken ct)
        {
            if (!IsUp) return Task.FromResult(GattCommunicationStatus.Unreachable);
            // The reply comes on another thread, as Windows' notifications do.
            _ = Task.Run(() => speaker.Answer(this, packet), ct);
            return Task.FromResult(GattCommunicationStatus.Success);
        }

        public Task CloseAsync(bool lost)
        {
            IsUp = false;
            return Task.CompletedTask;
        }

        public void Send(byte[] data)
        {
            if (IsUp) Received?.Invoke(data);
        }

        public void Drop()
        {
            IsUp = false;
            StatusChanged?.Invoke(false);
        }
    }
}
