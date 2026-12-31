namespace EdifierMrVolume.Core.Tests;

/// <summary>The connection loop against a simulated speaker, with its waits shortened.</summary>
public sealed class SpeakerConnectionTests : IAsyncDisposable
{
    private static readonly SpeakerConnection.Timing Fast =
        new(AskAgain: TimeSpan.FromMilliseconds(150), Reply: TimeSpan.FromMilliseconds(150), RetryStep: TimeSpan.FromMilliseconds(20));

    private readonly SimulatedSpeaker _speaker = new();
    private SpeakerConnection _connection;

    public SpeakerConnectionTests() => _connection = new SpeakerConnection(_speaker, Fast);

    public async ValueTask DisposeAsync() => await _connection.DisposeAsync();

    private static async Task Until(Func<bool> condition, string what)
    {
        for (var i = 0; i < 500; i++)
        {
            if (condition()) return;
            await Task.Delay(10);
        }
        Assert.Fail($"Not within 5 s: {what}");
    }

    private async Task Connect()
    {
        _connection.Start();
        await Until(() => _connection is { State: SpeakerState.Connected, StillAsking: false, Volume: not null }, "connected and read");
    }

    [Fact]
    public async Task Reads_everything_once()
    {
        await Connect();
        Assert.Equal(new VolumeLevel(3, 30), _connection.Volume);
        Assert.Equal("EDIFIER MR4.5", _connection.DeviceName);
        Assert.Equal((byte)1, _connection.HdAudioCodec?.Mode);
        Assert.Equal((byte)1, _connection.AudioChannel?.Channel);
        Assert.True(_connection.PromptTone?.Enabled);
        Assert.Equal((byte)5, _connection.AudioDecoding);
        foreach (var query in EdifierProtocol.ConnectQueries.Concat(EdifierProtocol.FeatureQueries(_connection.Capabilities)))
            Assert.Equal(1, _speaker.Asked(query));
    }

    [Theory]
    [InlineData(EdifierProtocol.CmdGetCapabilities)]
    [InlineData(EdifierProtocol.CmdGetHdAudioCodec)]
    [InlineData(EdifierProtocol.CmdGetEq)]
    public async Task A_lost_reply_is_asked_for_again(byte command)
    {
        _speaker.Lose[command] = 2;
        await Connect();
        Assert.Equal(3, _speaker.Asked(command));
        Assert.NotNull(_connection.Capabilities);
        Assert.NotNull(_connection.HdAudioCodec);
        Assert.NotNull(_connection.Equalizer);
    }

    [Fact]
    public async Task A_speaker_without_a_feature_list_is_left_alone_after_a_few_tries()
    {
        _speaker.Lose[EdifierProtocol.CmdGetCapabilities] = int.MaxValue;
        await Connect();
        Assert.Equal(4, _speaker.Asked(EdifierProtocol.CmdGetCapabilities));
        Assert.Null(_connection.Capabilities);
        Assert.Equal(0, _speaker.Asked(EdifierProtocol.CmdGetHdAudioCodec));
        await Task.Delay(400);
        Assert.Equal(4, _speaker.Asked(EdifierProtocol.CmdGetCapabilities));
    }

    /// <summary>The panel already shows the new choice, so it must hear that the old value stayed.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_setting_the_speaker_did_not_take_is_reported_again(bool readBackLostOnce)
    {
        await Connect();
        _speaker.Refuse[EdifierProtocol.CmdSetHdAudioCodec] = [0];
        if (readBackLostOnce) _speaker.Lose[EdifierProtocol.CmdGetHdAudioCodec] = 1;
        var reported = 0;
        _connection.StateChanged += (_, _) => Interlocked.Increment(ref reported);
        Assert.True(_connection.RequestHdAudioCodec(2));
        await Until(() => Volatile.Read(ref reported) > 0, "a StateChanged");
        Assert.Equal((byte)1, _connection.HdAudioCodec?.Mode);
    }

    [Fact]
    public async Task A_sound_mode_the_speaker_did_not_take_is_reported_again()
    {
        await Connect();
        _speaker.Refuse[EdifierProtocol.CmdSetSoundMode] = [0];
        var reported = 0;
        _connection.StateChanged += (_, _) => Interlocked.Increment(ref reported);
        Assert.True(_connection.RequestSoundMode(0));
        await Until(() => Volatile.Read(ref reported) > 0, "a StateChanged");
        Assert.Equal(2, _connection.SoundMode?.Mode);
    }

    /// <summary>The panel keeps a note of an unfinished change until it hears the speaker has it all.</summary>
    [Fact]
    public async Task A_finished_equalizer_change_is_reported()
    {
        await Connect();
        var flat = new int[_connection.Equalizer!.Bands.Count];
        var reported = false;
        _connection.StateChanged += (_, _) => reported |= _connection.Equalizer?.Steps.SequenceEqual(flat) == true;
        Assert.True(_connection.RequestEqualizer(flat));
        await Until(() => Volatile.Read(ref reported), "a StateChanged with the new curve");
        Assert.Equal(2, _speaker.Asked(EdifierProtocol.CmdGetEq));
    }

    [Fact]
    public async Task Switching_the_equalizer_base_rewrites_band_zero_and_keeps_the_curve()
    {
        await Connect();
        var originalSteps = _connection.Equalizer!.Steps;
        Assert.Equal(EdifierProtocol.EqBaseMusic, _connection.Equalizer.Slot);

        Assert.True(_connection.RequestEqualizerBase(EdifierProtocol.EqBaseMonitor));
        await Until(() => _connection.Equalizer?.Slot == EdifierProtocol.EqBaseMonitor, "Monitor base");
        await Until(() => _speaker.Asked(EdifierProtocol.CmdGetEq) == 2, "EQ read back");
        Assert.Equal(1, _speaker.Asked(EdifierProtocol.CmdSetEqBand));
        Assert.Equal(originalSteps, _connection.Equalizer!.Steps);
    }

    [Fact]
    public async Task Changing_the_equalizer_base_and_curve_together_keeps_both()
    {
        await Connect();
        var flat = new int[_connection.Equalizer!.Bands.Count];
        Assert.True(_connection.RequestEqualizerBase(EdifierProtocol.EqBaseMonitor));
        Assert.True(_connection.RequestEqualizer(flat));
        await Until(() => _connection.Equalizer is { Slot: EdifierProtocol.EqBaseMonitor } eq && eq.Steps.SequenceEqual(flat),
            "Monitor base and flat curve");
    }

    [Fact]
    public async Task A_new_codec_is_read_back_and_so_is_what_is_decoded()
    {
        await Connect();
        Assert.True(_connection.RequestHdAudioCodec(2));
        await Until(() => _connection.HdAudioCodec?.Mode == 2, "the new codec");
        await Until(() => _speaker.Asked(EdifierProtocol.CmdGetAudioDecoding) == 2, "the decoding asked again");
    }

    /// <summary>
    /// The MR5BT echoes [group, mode] on 0x92 and then restarts its Bluetooth stack without
    /// answering the 0x91 read-back; the echoed mode must stick instead of snapping back.
    /// </summary>
    [Fact]
    public async Task An_echoed_codec_on_set_sticks_when_the_read_back_goes_unanswered()
    {
        _speaker.EchoLdacOnSet = true;
        await Connect();
        _speaker.Lose[EdifierProtocol.CmdGetHdAudioCodec] = 10;
        Assert.True(_connection.RequestHdAudioCodec(2));
        await Until(() => _speaker.Asked(EdifierProtocol.CmdGetHdAudioCodec) >= 3, "both read-back tries elapsed");
        Assert.Equal((byte)2, _connection.HdAudioCodec?.Mode);
    }

    [Fact]
    public async Task A_name_counts_as_saved_only_when_the_speaker_says_so()
    {
        await Connect();
        Assert.True(await _connection.SetModelNameAsync("Desk"));
        await Until(() => _connection.DeviceName == "Desk", "the new name");

        _speaker.Refuse[EdifierProtocol.CmdSetModelName] = [0];
        Assert.False(await _connection.SetModelNameAsync("Shelf"));

        _speaker.Refuse.Clear();
        _speaker.Lose[EdifierProtocol.CmdSetModelName] = 1;
        Assert.False(await _connection.SetModelNameAsync("Shelf"));
    }

    [Fact]
    public async Task Power_saving_is_unknown_on_a_speaker_that_says_it_cannot_switch_it()
    {
        _speaker.ReportMr5btFeatures();
        await Connect();
        Assert.Equal(1, _speaker.Asked(EdifierProtocol.CmdGetPowerSaving));
        Assert.Null(_connection.PowerSaving);
        Assert.False(_connection.RequestPowerSaving(true));
        Assert.NotNull(_connection.HdAudioCodec);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(int.MaxValue)] // no feature list: the answer to 0xB1 counts
    public async Task Power_saving_is_shown_otherwise(int lostFeatureLists)
    {
        _speaker.Lose[EdifierProtocol.CmdGetCapabilities] = lostFeatureLists;
        await Connect();
        Assert.False(_connection.PowerSaving);
        Assert.True(_connection.RequestPowerSaving(true));
    }

    [Fact]
    public async Task A_lost_link_is_reported_before_the_wait_for_the_next_try()
    {
        _connection = new SpeakerConnection(_speaker, Fast with { RetryStep = TimeSpan.FromMinutes(1) });
        await Connect();
        _speaker.DropLink();
        await Until(() => _connection.State == SpeakerState.Searching, "searching");
        Assert.Null(_connection.Volume);
        Assert.False(_connection.RequestPowerSaving(true));
        Assert.False(await _connection.SetModelNameAsync("Desk").WaitAsync(TimeSpan.FromSeconds(1)));
    }

    /// <summary>No rename may be left waiting when the link goes, whatever the moment.</summary>
    [Fact]
    public async Task Every_rename_is_answered_when_the_link_drops()
    {
        await Connect();
        for (var round = 0; round < 20; round++)
        {
            await Until(() => _connection.Capabilities is not null, "connected again");
            var renames = Task.Run(async () =>
            {
                var tasks = new List<Task<bool>>();
                while (_connection.Capabilities is not null) tasks.Add(_connection.SetModelNameAsync("Desk"));
                await Task.WhenAll(tasks);
            });
            _speaker.DropLink();
            await _connection.StopAsync();
            await renames.WaitAsync(TimeSpan.FromSeconds(5));
            _connection.Start();
        }
    }

    [Fact]
    public async Task An_equalizer_change_cut_off_by_the_link_is_recognised()
    {
        await Connect();
        var own = _connection.Equalizer!.Steps;
        var flat = new int[own.Length];
        var unfinished = EqPresets.Started(null, own, flat);

        _speaker.DropAfterBands = 2; // of the three that aren't flat
        Assert.True(_connection.RequestEqualizer(flat));
        await Until(() => _connection.Equalizer is null, "the link to drop");
        await Until(() => _connection.Equalizer is not null, "the next connection");

        var left = _connection.Equalizer!.Steps;
        Assert.Equal([0, 0, 0, 2, 0, 0, 0, 0, 0], left);
        Assert.True(EqPresets.StoppedHalfway(unfinished, left));
    }

    /// <summary>One bad answer can be Windows' fault; another device keeps answering so.</summary>
    [Fact]
    public async Task A_device_without_the_service_is_ignored_after_three_answers()
    {
        const ulong other = 0xAABBCCDDEEFF;
        _speaker.Advertising.Insert(0, other);
        _speaker.Unsupported.Add(other);
        await Connect();
        Assert.Equal([other, other, other, SimulatedSpeaker.Address], _speaker.Opened);

        // Connect to speaker off and on: a fresh look.
        await _connection.StopAsync();
        _speaker.Unsupported.Clear();
        await Connect();
        Assert.Equal(other, _speaker.Opened[^1]);
    }

    [Fact]
    public async Task A_Windows_call_that_never_ends_is_given_up()
    {
        var call = new TaskCompletionSource<string>();
        CancellationToken seen = default;
        string? discarded = null;
        var error = await Assert.ThrowsAsync<IOException>(() => BluetoothSpeakerLink.GiveUpAfterAsync(
            token =>
            {
                seen = token;
                return call.Task;
            },
            TimeSpan.FromMilliseconds(50), "waiting", late => discarded = late, CancellationToken.None));
        Assert.Contains("did not finish waiting", error.Message);
        Assert.True(seen.IsCancellationRequested);

        call.SetResult("late");
        Assert.Equal("late", discarded);
    }

    [Fact]
    public async Task A_Windows_call_stops_waiting_when_the_connection_stops()
    {
        using var stop = new CancellationTokenSource(50);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => BluetoothSpeakerLink.GiveUpAfterAsync(
            _ => new TaskCompletionSource<int>().Task, TimeSpan.FromMinutes(1), "waiting", null, stop.Token));
    }
}
