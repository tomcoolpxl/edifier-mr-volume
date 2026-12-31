namespace EdifierMrVolume.Core.Tests;

/// <summary>Byte sequences captured from a real MR4.5 on 2026-11-15.</summary>
public class EdifierProtocolTests
{
    private static byte[] Bytes(string hex) => Convert.FromHexString(hex.Replace(" ", ""));

    [Fact]
    public void GetVolume_matches_captured_packet() =>
        Assert.Equal(Bytes("AA 0C 66 00 00 1C"), EdifierProtocol.GetVolume());

    [Theory]
    [InlineData(15, "AA 0C 67 00 01 0F 2D")]
    [InlineData(16, "AA 0C 67 00 01 10 2E")]
    public void SetVolume_matches_captured_packet(int level, string expected) =>
        Assert.Equal(Bytes(expected), EdifierProtocol.SetVolume(level));

    [Theory]
    [InlineData(-5, 0)]
    [InlineData(31, 30)]
    [InlineData(200, 30)]
    public void SetVolume_clamps_to_range(int requested, byte sent) =>
        Assert.Equal(sent, EdifierProtocol.SetVolume(requested)[5]);

    [Theory]
    [InlineData("BB EC 66 00 02 1E 13 40", 19)]
    [InlineData("BB EC 66 00 02 1E 10 3D", 16)]
    [InlineData("BB EC 66 00 02 1E 0F 3C", 15)]
    public void Volume_reply_decodes_as_max_then_current(string reply, int current)
    {
        var frame = Assert.Single(EdifierProtocol.ParseFrames(Bytes(reply)));
        Assert.True(frame.ChecksumOk);
        Assert.True(EdifierProtocol.TryDecodeVolume(frame, out var level));
        Assert.Equal(new VolumeLevel(current, 30), level);
    }

    [Fact]
    public void Set_ack_is_not_a_volume()
    {
        var frame = Assert.Single(EdifierProtocol.ParseFrames(Bytes("BB EC 67 00 01 01 10")));
        Assert.True(frame.ChecksumOk);
        Assert.Equal(EdifierProtocol.CmdSetVolume, frame.Command);
        Assert.False(EdifierProtocol.TryDecodeVolume(frame, out _));
    }

    [Fact]
    public void Bad_checksum_is_rejected()
    {
        var frame = Assert.Single(EdifierProtocol.ParseFrames(Bytes("BB EC 66 00 02 1E 13 41")));
        Assert.False(frame.ChecksumOk);
        Assert.False(EdifierProtocol.TryDecodeVolume(frame, out _));
    }

    [Fact]
    public void Two_frames_in_one_notification_are_split()
    {
        var frames = EdifierProtocol.ParseFrames(Bytes("BB EC 67 00 01 01 10 BB EC 66 00 02 1E 0F 3C"));
        Assert.Equal([EdifierProtocol.CmdSetVolume, EdifierProtocol.CmdGetVolume], frames.Select(f => f.Command));
    }

    [Theory]
    [InlineData("")]
    [InlineData("00 01 02 03 04 05 06")]
    [InlineData("BB EC 66 00 05 1E")]
    public void Garbage_and_truncated_data_yield_no_frames(string hex) =>
        Assert.Empty(EdifierProtocol.ParseFrames(Bytes(hex)));

    [Theory]
    [InlineData("00006303-0000-1000-8000-00805f9b34fb", "MR4.5")]
    [InlineData("0000f300-0000-1000-8000-00805f9b34fb", "MR3")]
    [InlineData("00003a01-0000-1000-8000-00805f9b34fb", "MR5")]
    [InlineData("00000a03-0000-1000-8000-00805f9b34fb", "MR5BT")]
    public void Advertised_uuid_maps_to_model(string uuid, string model) =>
        Assert.Equal(model, EdifierProtocol.ModelForAdvertisedUuid(new Guid(uuid))?.Name);

    [Theory]
    [InlineData("48096303-1a48-11e9-ab14-d663bd873d93", "MR4.5")]
    [InlineData("4809f301-1a48-11e9-ab14-d663bd873d93", "MR3")]
    [InlineData("48093a01-1a48-11e9-ab14-d663bd873d93", "MR5")]
    [InlineData("48097e03-1a48-11e9-ab14-d663bd873d93", "MR5 (8625)")]
    [InlineData("48090a03-1a48-11e9-ab14-d663bd873d93", "MR5BT")]
    public void Control_service_maps_to_model(string uuid, string model) =>
        Assert.Equal(model, EdifierProtocol.ModelForService(new Guid(uuid))?.Name);

    [Fact]
    public void Generic_services_are_not_a_model() =>
        Assert.Null(EdifierProtocol.ModelForService(new Guid("00001800-0000-1000-8000-00805f9b34fb")));

    [Fact]
    public void Sound_mode_reply_decodes()
    {
        var frame = Assert.Single(EdifierProtocol.ParseFrames(Bytes("BB EC D5 00 07 00 02 00 1E 03 00 01 A7")));
        Assert.True(EdifierProtocol.TryDecodeSoundMode(frame, out var state));
        Assert.Equal(0, state.Mode);
        Assert.Equal("Monitor", state.Name);
        Assert.Equal(Bytes("02 00 1E 03 00 01"), state.Tuning);
    }

    /// <summary>The exact packet that switched the MR4.5 to Music in the 2026-11-16 test.</summary>
    [Fact]
    public void Switching_to_music_echoes_the_tuning_bytes()
    {
        var frame = Assert.Single(EdifierProtocol.ParseFrames(Bytes("BB EC D5 00 07 00 02 00 1E 03 00 01 A7")));
        Assert.True(EdifierProtocol.TryDecodeSoundMode(frame, out var state));
        Assert.Equal(Bytes("AA 0C C4 00 07 01 02 00 1E 03 00 01 A6"), EdifierProtocol.SetSoundMode(state, 1));
    }

    /// <summary>A short payload once changed the room tuning; it must never be echoed.</summary>
    [Fact]
    public void Short_or_long_sound_mode_replies_are_rejected()
    {
        var shortFrame = Assert.Single(EdifierProtocol.ParseFrames(Bytes("BB EC D5 00 06 00 02 1E 03 00 01 A5")));
        Assert.False(EdifierProtocol.TryDecodeSoundMode(shortFrame, out _));
        Assert.Throws<ArgumentException>(() => EdifierProtocol.SetSoundMode(new EdifierProtocol.SoundState(0, [2, 0, 0x1E]), 1));
    }

    /// <summary>A tested MR4.5: 30 Hz at 24 dB per octave, 0 dB space, desktop control on.</summary>
    [Fact]
    public void Room_tuning_decodes_from_the_sound_mode_reply()
    {
        var frame = Assert.Single(EdifierProtocol.ParseFrames(Bytes("BB EC D5 00 07 00 02 00 1E 03 00 01 A7")));
        Assert.True(EdifierProtocol.TryDecodeSoundMode(frame, out var state));
        Assert.True(EdifierProtocol.TryDecodeRoomTuning(state, out var tuning));
        Assert.Equal(new EdifierProtocol.RoomTuning(30, 3, 0, true), tuning);
        Assert.Equal(24, tuning.SlopeDbPerOctave);
        Assert.Equal("Full bass", RoomPresets.MatchBass(tuning)?.Name);
    }

    /// <summary>
    /// Space −2 dB from Custom mode: mode, index and DSP byte echoed. The payload is the one
    /// omarchy-edifier-mr5 read back after ConneX set 30 Hz / −24 dB/oct / −2 dB / desktop on.
    /// </summary>
    [Fact]
    public void Setting_room_tuning_echoes_mode_index_and_dsp_byte()
    {
        var custom = new EdifierProtocol.SoundState(2, Bytes("02 00 1E 03 00 01"));
        Assert.Equal(Bytes("AA 0C C4 00 07 02 02 00 1E 03 02 01 A9"),
            EdifierProtocol.SetRoomTuning(custom, new EdifierProtocol.RoomTuning(30, 3, 2, true)));
        var monitor = new EdifierProtocol.SoundState(0, Bytes("02 00 1E 03 00 01"));
        Assert.Equal(Bytes("AA 0C C4 00 07 00 02 00 50 03 00 00 D6"),
            EdifierProtocol.SetRoomTuning(monitor, new EdifierProtocol.RoomTuning(80, 3, 0, false)));
    }

    /// <summary>
    /// A room-tuning change and a mode switch asked for together: the tuning goes first, and
    /// the mode switch built after the speaker took it carries the new tuning, not the old one.
    /// </summary>
    [Fact]
    public void A_mode_switch_after_a_tuning_change_keeps_the_new_tuning()
    {
        var monitor = new EdifierProtocol.SoundState(0, Bytes("02 00 1E 03 00 01"));
        var wall = new EdifierProtocol.RoomTuning(30, 3, 2, true);

        var first = SoundWrites.Next(monitor, mode: 1, tuning: wall, out var forTuning);
        Assert.True(forTuning);
        Assert.Equal(EdifierProtocol.SetRoomTuning(monitor, wall), first);

        // The speaker acked it: its state is what was written.
        var afterTuning = new EdifierProtocol.SoundState(first![5], first[6..12]);
        var second = SoundWrites.Next(afterTuning, mode: 1, tuning: wall, out forTuning);
        Assert.False(forTuning);
        Assert.Equal(Bytes("AA 0C C4 00 07 01 02 00 1E 03 02 01 A8"), second);

        var afterMode = new EdifierProtocol.SoundState(second![5], second[6..12]);
        Assert.Null(SoundWrites.Next(afterMode, mode: 1, tuning: wall, out _));
    }

    [Fact]
    public void Nothing_is_written_when_nothing_changes()
    {
        var music = new EdifierProtocol.SoundState(1, Bytes("02 00 1E 03 00 01"));
        Assert.Null(SoundWrites.Next(music, mode: 1, tuning: null, out _));
        Assert.Null(SoundWrites.Next(music, mode: null, tuning: new EdifierProtocol.RoomTuning(30, 3, 0, true), out _));
        Assert.Null(SoundWrites.Next(null, mode: 2, tuning: null, out _));
        Assert.Null(SoundWrites.Next(music, mode: 7, tuning: null, out _));
    }

    /// <summary>A room setting this app doesn't know is never written, but the mode still switches with it echoed.</summary>
    [Fact]
    public void An_unknown_tuning_still_lets_the_mode_switch()
    {
        var unknown = new EdifierProtocol.SoundState(0, Bytes("02 01 1E 03 00 01"));
        var packet = SoundWrites.Next(unknown, mode: 2, tuning: new EdifierProtocol.RoomTuning(50, 3, 0, true), out var forTuning);
        Assert.False(forTuning);
        Assert.Equal(EdifierProtocol.SetSoundMode(unknown, 2), packet);
    }

    /// <summary>
    /// What the speaker held after the malformed write (low cut 3, slope 0, space 1, desktop 0xA5),
    /// and the DSP-reset byte, are never taken as a base to write from.
    /// </summary>
    [Theory]
    [InlineData("02 00 03 00 01 A5")]
    [InlineData("02 01 1E 03 00 01")]
    [InlineData("02 00 1E 04 00 01")]
    [InlineData("02 00 1E 03 05 01")]
    [InlineData("02 00 21 03 00 01")]
    public void Unknown_room_tuning_is_not_decoded_or_written(string tuning)
    {
        var state = new EdifierProtocol.SoundState(0, Bytes(tuning));
        Assert.False(EdifierProtocol.TryDecodeRoomTuning(state, out _));
        Assert.Throws<ArgumentException>(() =>
            EdifierProtocol.SetRoomTuning(state, new EdifierProtocol.RoomTuning(30, 3, 0, true)));
    }

    [Theory]
    [InlineData(15, 3, 0)]
    [InlineData(105, 3, 0)]
    [InlineData(33, 3, 0)]
    [InlineData(30, 4, 0)]
    [InlineData(30, 3, 5)]
    [InlineData(30, -1, 0)]
    public void Out_of_range_room_tuning_is_refused(int lowCut, int slope, int space)
    {
        var state = new EdifierProtocol.SoundState(0, Bytes("02 00 1E 03 00 01"));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            EdifierProtocol.SetRoomTuning(state, new EdifierProtocol.RoomTuning(lowCut, slope, space, true)));
    }

    [Fact]
    public void A_bass_cut_without_a_choice_matches_none() =>
        Assert.Null(RoomPresets.MatchBass(new EdifierProtocol.RoomTuning(35, 2, 0, true)));

    /// <summary>The limit stops the app from raising the volume; going down is one step at a time.</summary>
    [Theory]
    [InlineData(27, 28, 30, 24, 27)] // a step down from above the limit, set by the knob
    [InlineData(30, 28, 30, 24, 28)] // never higher than where the knob put it
    [InlineData(25, 20, 30, 24, 24)] // up to the limit, not past it
    [InlineData(10, 20, 30, null, 10)]
    [InlineData(40, 5, 30, null, 30)]
    [InlineData(-1, 5, 30, 24, 0)]
    public void Volume_requests_follow_the_limit(int requested, int current, int max, int? limit, int expected) =>
        Assert.Equal(expected, VolumeRules.Clamp(requested, current, max, limit));

    [Fact]
    public void Power_off_packet() => Assert.Equal(Bytes("AA 0C CE 00 00 84"), EdifierProtocol.PowerOff());

    /// <summary>Power saving as the MR4.5 reported it on 2026-11-16 (knob push and query reply).</summary>
    [Theory]
    [InlineData("BB EC B1 00 01 00 59", false)]
    [InlineData("BB EC B1 00 01 01 5A", true)]
    public void Power_saving_reply_decodes(string hex, bool expected)
    {
        var frame = Assert.Single(EdifierProtocol.ParseFrames(Bytes(hex)));
        Assert.True(EdifierProtocol.TryDecodePowerSaving(frame, out var on));
        Assert.Equal(expected, on);
    }

    [Fact]
    public void Power_saving_packets()
    {
        Assert.Equal(Bytes("AA 0C B2 00 01 00 69"), EdifierProtocol.SetPowerSaving(false));
        Assert.Equal(Bytes("AA 0C B2 00 01 01 6A"), EdifierProtocol.SetPowerSaving(true));
        Assert.Equal(Bytes("AA 0C B1 00 00 67"), EdifierProtocol.BuildCommand(EdifierProtocol.CmdGetPowerSaving));
    }

    /// <summary>An MR4.5's custom EQ reply, captured 2026-11-16 (curve "Sound Effects").</summary>
    private const string EqReply =
        "BB EC 43 00 38 0C 09 01 00 00 3E 09 01 00 7D 05 02 00 FA 06 03 01 F4 08 04 03 E8 06 05 07 D0 06 " +
        "06 0F A0 06 07 1F 40 06 08 3E 80 06 A3 63 F6 6A 53 6F 75 6E 64 20 45 66 66 65 63 74 73 1D";

    private static EdifierProtocol.EqCurve CapturedCurve()
    {
        var frame = Assert.Single(EdifierProtocol.ParseFrames(Bytes(EqReply)));
        Assert.True(EdifierProtocol.TryDecodeEq(frame, out var curve));
        return curve;
    }

    [Fact]
    public void Eq_reply_decodes()
    {
        var curve = CapturedCurve();
        Assert.Equal(12, curve.Layout);
        Assert.Equal(6, curve.Flat);
        Assert.Equal(1, curve.Slot);
        Assert.Equal([62, 125, 250, 500, 1000, 2000, 4000, 8000, 16000], curve.Bands.Select(b => b.Frequency));
        Assert.Equal([3, -1, 0, 2, 0, 0, 0, 0, 0], curve.Steps);
    }

    /// <summary>The packet that raised 62 Hz from 10 to 11 in the 2026-11-16 test.</summary>
    [Fact]
    public void Setting_a_band_echoes_slot_index_and_frequency()
    {
        var curve = CapturedCurve();
        Assert.Equal(Bytes("AA 0C 44 00 05 01 00 00 3E 0B 49"), EdifierProtocol.SetEqBand(curve, 0, 11));
        Assert.Equal(Bytes("AA 0C 44 00 05 01 08 3E 80 0C D2"), EdifierProtocol.SetEqBand(curve, 8, 99)); // clamped to 12
    }

    /// <summary>
    /// Switching the custom EQ base sound (0 = Monitor, 1 = Music) rewrites band 0 with its current
    /// gain and the new base byte; verified on an MR5BT (firmware 1.0.3).
    /// </summary>
    [Fact]
    public void Setting_the_eq_base_mode_rewrites_band_zero_with_its_current_gain()
    {
        var curve = CapturedCurve(); // Slot = 1 (Music), band 0 = 62 Hz at gain 9
        Assert.Equal(Bytes("AA 0C 44 00 05 00 00 00 3E 09 46"),
            EdifierProtocol.SetEqBaseMode(curve, EdifierProtocol.EqBaseMonitor));
        Assert.Equal(Bytes("AA 0C 44 00 05 01 00 00 3E 09 47"),
            EdifierProtocol.SetEqBaseMode(curve.WithSlot(0), EdifierProtocol.EqBaseMusic));
        Assert.Throws<ArgumentOutOfRangeException>(() => EdifierProtocol.SetEqBaseMode(curve, 2));
    }

    [Fact]
    public void Short_eq_replies_are_rejected()
    {
        // Valid checksum, but 9 bands announced and only one sent.
        var frame = Assert.Single(EdifierProtocol.ParseFrames(Bytes("BB EC 43 00 07 0C 09 01 00 00 3E 09 4E")));
        Assert.True(frame.ChecksumOk);
        Assert.False(EdifierProtocol.TryDecodeEq(frame, out _));
    }

    private static EdifierProtocol.EqCurve CurveWith(int[] steps)
    {
        var curve = CapturedCurve();
        for (var i = 0; i < steps.Length; i++) curve = curve.WithGain(i, curve.Flat + steps[i]);
        return curve;
    }

    /// <summary>A first-time user's own curve becomes Custom and is kept for later.</summary>
    [Fact]
    public void First_use_keeps_the_users_own_curve_as_custom()
    {
        var own = CapturedCurve(); // +3/-1/0/+2: no preset
        var (choice, custom) = EqPresets.Resolve(null, null, own);
        Assert.Equal(EqPresets.CustomName, choice);
        Assert.Equal([3, -1, 0, 2, 0, 0, 0, 0, 0], custom);
    }

    [Fact]
    public void First_use_with_a_preset_curve_shows_the_preset()
    {
        var curve = CurveWith(EqPresets.Find("Deep bass")!.StepsFor(CapturedCurve()));
        var (choice, custom) = EqPresets.Resolve(null, null, curve);
        Assert.Equal("Deep bass", choice);
        Assert.Null(custom);
    }

    /// <summary>After picking a preset, the user's curve stays saved for going back to Custom.</summary>
    [Fact]
    public void A_preset_keeps_the_saved_custom_curve()
    {
        int[] mine = [4, 5, 4, 2, 0, 0, 0, 0, 0];
        var curve = CurveWith(EqPresets.Find("Balanced")!.StepsFor(CapturedCurve()));
        var (choice, custom) = EqPresets.Resolve("Balanced", mine, curve);
        Assert.Equal("Balanced", choice);
        Assert.Same(mine, custom);
    }

    [Fact]
    public void Custom_stays_custom_even_when_it_equals_a_preset()
    {
        var steps = EqPresets.Find("Deep + balanced")!.StepsFor(CapturedCurve());
        var (choice, custom) = EqPresets.Resolve(EqPresets.CustomName, [4, 5, 4, 2, 0, 0, 0, 0, 0], CurveWith(steps));
        Assert.Equal(EqPresets.CustomName, choice);
        Assert.Equal(steps, custom);
    }

    /// <summary>A preset changed in the phone app becomes the user's Custom curve.</summary>
    [Fact]
    public void A_preset_changed_elsewhere_becomes_custom()
    {
        var (choice, custom) = EqPresets.Resolve("Deep bass", [4, 5, 4, 2, 0, 0, 0, 0, 0], CapturedCurve());
        Assert.Equal(EqPresets.CustomName, choice);
        Assert.Equal([3, -1, 0, 2, 0, 0, 0, 0, 0], custom);
    }

    [Fact]
    public void Presets_match_by_band_frequency()
    {
        var curve = CapturedCurve(); // +3/-1/0/+2: no preset
        Assert.Null(EqPresets.Match(curve));

        var deepBalanced = EqPresets.Find("Deep + balanced")!;
        var steps = deepBalanced.StepsFor(curve);
        Assert.Equal([3, -2, 0, 0, 0, 2, 0, 0, 0], steps);
        var applied = curve;
        for (var i = 0; i < steps.Length; i++) applied = applied.WithGain(i, applied.Flat + steps[i]);
        Assert.Same(deepBalanced, EqPresets.Match(applied));
    }

    [Fact]
    public void Firmware_reply_decodes()
    {
        var frame = Assert.Single(EdifierProtocol.ParseFrames(Bytes("BB EC C6 00 03 01 00 00 71")));
        Assert.True(EdifierProtocol.TryDecodeFirmware(frame, out var version));
        Assert.Equal("1.0.0", version);
    }

    [Fact]
    public void Model_name_reply_decodes()
    {
        var frame = Assert.Single(EdifierProtocol.ParseFrames(
            Bytes("BB EC C9 00 0D 45 44 49 46 49 45 52 20 4D 52 34 2E 35 CB")));
        Assert.True(EdifierProtocol.TryDecodeModelName(frame, out var name));
        Assert.Equal("EDIFIER MR4.5", name);
    }

    [Fact]
    public void Volume_reply_is_not_firmware_or_name()
    {
        var frame = Assert.Single(EdifierProtocol.ParseFrames(Bytes("BB EC 66 00 02 1E 13 40")));
        Assert.False(EdifierProtocol.TryDecodeFirmware(frame, out _));
        Assert.False(EdifierProtocol.TryDecodeModelName(frame, out _));
    }

    /// <summary>MR5 capture published by Edifier-IR-remote (PROTOCOL.md): same layout as the MR4.5.</summary>
    [Fact]
    public void Mr5_volume_capture_decodes()
    {
        var frame = Assert.Single(EdifierProtocol.ParseFrames(Bytes("BB EC 66 00 02 1E 08 35")));
        Assert.True(EdifierProtocol.TryDecodeVolume(frame, out var level));
        Assert.Equal(new VolumeLevel(8, 30), level);
    }

    /// <summary>Real captures from a China-domestic MR5BT (firmware 1.0.3).</summary>
    [Fact]
    public void Mr5bt_captures_decode()
    {
        var vol = Assert.Single(EdifierProtocol.ParseFrames(Bytes("BB EC 66 00 02 1E 0C 39")));
        Assert.True(EdifierProtocol.TryDecodeVolume(vol, out var level));
        Assert.Equal(new VolumeLevel(12, 30), level);

        var fw = Assert.Single(EdifierProtocol.ParseFrames(Bytes("BB EC C6 00 03 01 00 03 74")));
        Assert.True(EdifierProtocol.TryDecodeFirmware(fw, out var version));
        Assert.Equal("1.0.3", version);

        var name = Assert.Single(EdifierProtocol.ParseFrames(Bytes("BB EC C9 00 0D 45 44 49 46 49 45 52 20 4D 52 35 42 54 FF")));
        Assert.True(EdifierProtocol.TryDecodeModelName(name, out var modelName));
        Assert.Equal("EDIFIER MR5BT", modelName);

        var mode = Assert.Single(EdifierProtocol.ParseFrames(Bytes("BB EC D5 00 07 02 02 00 3C 02 04 01 CA")));
        Assert.True(EdifierProtocol.TryDecodeSoundMode(mode, out var sound));
        Assert.Equal(2, sound.Mode);
        Assert.True(EdifierProtocol.TryDecodeRoomTuning(sound, out var tuning));
        Assert.Equal(new EdifierProtocol.RoomTuning(60, 2, 4, true), tuning);

        var eq = Assert.Single(EdifierProtocol.ParseFrames(Bytes(
            "BB EC 43 00 31 0C 09 00 00 00 3E 06 01 00 7D 03 02 00 FA 06 03 01 F4 06 04 03 E8 06 05 07 D0 06 " +
            "06 0F A0 06 07 1F 40 06 08 3E 80 06 0B 45 58 6A E9 9F B3 E6 95 88 0F")));
        Assert.True(EdifierProtocol.TryDecodeEq(eq, out var curve));
        Assert.Equal(12, curve.Layout);
        Assert.Equal(0, curve.Slot);
        Assert.Equal([0, -3, 0, 0, 0, 0, 0, 0, 0], curve.Steps);
    }

    /// <summary>Live-verified MR5BT (1.0.3) capability bitmap and extra settings captures.</summary>
    [Fact]
    public void Mr5bt_extra_settings_decode_and_encode()
    {
        var d8 = Assert.Single(EdifierProtocol.ParseFrames(Bytes(
            "BB EC D8 00 1A 00 00 01 05 01 01 01 00 00 00 01 01 0A 1E 01 00 00 20 00 02 04 20 41 90 00 04 E8")));
        Assert.True(EdifierProtocol.TryDecodeCapabilities(d8, out var caps));
        Assert.True(caps.SupportsBtNameSet);
        Assert.True(caps.SupportsHiRes);
        Assert.True(caps.SupportsPromptTone);
        Assert.True(caps.SupportsHdAudioCodec);
        Assert.False(caps.SupportsEnergySaving);
        Assert.True(caps.SupportsAudioChannel);

        var tone = Assert.Single(EdifierProtocol.ParseFrames(Bytes("BB EC 86 00 02 02 01 32")));
        Assert.True(EdifierProtocol.TryDecodePromptTone(tone, out var prompt));
        Assert.Equal(new EdifierProtocol.PromptToneState(0x02, true), prompt);
        Assert.Equal(Bytes("AA 0C 87 00 03 02 01 00 43"), EdifierProtocol.SetPromptTone(0x02, false));

        var ldac = Assert.Single(EdifierProtocol.ParseFrames(Bytes("BB EC 91 00 02 0F 01 4A")));
        Assert.True(EdifierProtocol.TryDecodeHdAudioCodec(ldac, out var codec));
        Assert.Equal(new EdifierProtocol.HdAudioCodecState(0x0F, 1), codec);
        Assert.Equal(Bytes("AA 0C 92 00 02 0F 02 5B"), EdifierProtocol.SetHdAudioCodec(0x0F, 2));

        // Live MR5BT (1.0.3) echoes [group, mode] on 0x92 in ~30 ms right before restarting Bluetooth.
        var ldacEcho = Assert.Single(EdifierProtocol.ParseFrames(Bytes("BB EC 92 00 02 0F 01 4B")));
        Assert.True(EdifierProtocol.TryDecodeHdAudioCodec(ldacEcho, out var echoedCodec));
        Assert.Equal(new EdifierProtocol.HdAudioCodecState(0x0F, 1), echoedCodec);

        var ch = Assert.Single(EdifierProtocol.ParseFrames(Bytes("BB EC BB 00 02 04 01 69")));
        Assert.True(EdifierProtocol.TryDecodeAudioChannel(ch, out var channel));
        Assert.Equal(new EdifierProtocol.AudioChannelState(0x04, 1), channel);
        Assert.Equal(Bytes("AA 0C BC 00 02 04 02 7A"), EdifierProtocol.SetAudioChannel(0x04, 2));

        var hiRes = Assert.Single(EdifierProtocol.ParseFrames(Bytes("BB EC 68 00 01 0D 1D")));
        Assert.True(EdifierProtocol.TryDecodeAudioDecoding(hiRes, out var decoding));
        Assert.Equal(0x0D, decoding);

        var rename = EdifierProtocol.SetModelName("EDIFIER MR5BT");
        Assert.Equal(EdifierProtocol.CmdSetModelName, rename[2]);
        Assert.Equal(13, rename[4]);
        Assert.Throws<ArgumentException>(() => EdifierProtocol.SetModelName("   "));
        Assert.Throws<ArgumentException>(() => EdifierProtocol.SetModelName(new string('A', 31)));
    }

    [Theory]
    [InlineData(null, null, true)]
    [InlineData(30, null, true)]
    [InlineData(30, 24, true)]
    [InlineData(null, 24, true)]
    [InlineData(35, null, false)]
    [InlineData(null, 12, false)]
    [InlineData(30, 12, false)]
    public void A_named_bass_choice_refuses_exact_values_that_differ(int? lowCutHz, int? slope, bool agrees)
    {
        var fullBass = RoomPresets.Bass.Single(b => b.Name == "Full bass");
        Assert.Equal(agrees, RoomPresets.Conflict(fullBass, lowCutHz, slope) is null);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(255)]
    public void Audio_channel_takes_only_its_two_values(byte channel) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => EdifierProtocol.SetAudioChannel(4, channel));

    [Fact]
    public void Audio_channel_echoes_the_group_the_speaker_reported()
    {
        Assert.Equal([0x04, 0x01], EdifierProtocol.SetAudioChannel(4, 1)[5..7]);
        Assert.Equal([0x04, 0x02], EdifierProtocol.SetAudioChannel(4, 2)[5..7]);
    }

    [Fact]
    public void Ldac_takes_only_its_three_modes() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => EdifierProtocol.SetHdAudioCodec(0x0F, 3));

    /// <summary>Empty, short and unknown replies to the feature queries are not taken as a state to write from.</summary>
    [Theory]
    [InlineData(EdifierProtocol.CmdGetPromptTone, new byte[0])]
    [InlineData(EdifierProtocol.CmdGetPromptTone, new byte[] { 2 })]
    [InlineData(EdifierProtocol.CmdGetPromptTone, new byte[] { 2, 2 })]
    [InlineData(EdifierProtocol.CmdGetHdAudioCodec, new byte[0])]
    [InlineData(EdifierProtocol.CmdGetHdAudioCodec, new byte[] { 15 })]
    [InlineData(EdifierProtocol.CmdGetHdAudioCodec, new byte[] { 15, 3 })]
    [InlineData(EdifierProtocol.CmdSetHdAudioCodec, new byte[] { 1 })]
    [InlineData(EdifierProtocol.CmdSetHdAudioCodec, new byte[] { 0 })]
    [InlineData(EdifierProtocol.CmdSetHdAudioCodec, new byte[] { 15, 3 })]
    [InlineData(EdifierProtocol.CmdGetAudioChannel, new byte[0])]
    [InlineData(EdifierProtocol.CmdGetAudioChannel, new byte[] { 4 })]
    [InlineData(EdifierProtocol.CmdGetAudioDecoding, new byte[0])]
    public void Short_or_unknown_feature_replies_are_rejected(byte command, byte[] payload) =>
        Assert.False(DecodesAsFeature(new Frame(0xBB, 0xEC, command, payload, ChecksumOk: true)));

    [Theory]
    [InlineData(EdifierProtocol.CmdGetPromptTone, new byte[] { 2, 1 })]
    [InlineData(EdifierProtocol.CmdGetHdAudioCodec, new byte[] { 15, 1 })]
    [InlineData(EdifierProtocol.CmdGetAudioChannel, new byte[] { 4, 1 })]
    [InlineData(EdifierProtocol.CmdGetAudioDecoding, new byte[] { 13 })]
    public void Damaged_feature_replies_are_rejected(byte command, byte[] payload)
    {
        Assert.True(DecodesAsFeature(new Frame(0xBB, 0xEC, command, payload, ChecksumOk: true)));
        Assert.False(DecodesAsFeature(new Frame(0xBB, 0xEC, command, payload, ChecksumOk: false)));
    }

    private static bool DecodesAsFeature(Frame frame) =>
        EdifierProtocol.TryDecodePromptTone(frame, out _)
        || EdifierProtocol.TryDecodeHdAudioCodec(frame, out _)
        || EdifierProtocol.TryDecodeAudioChannel(frame, out _)
        || EdifierProtocol.TryDecodeAudioDecoding(frame, out _);

    /// <summary>The queries only checked on an MR5BT: decoding, prompt tone, LDAC, channel.</summary>
    private static readonly byte[] FeatureOnlyQueries = [0x68, 0x86, 0x91, 0xBB];

    private static Frame CapabilitiesReply(byte[] payload, bool checksumOk = true) =>
        new(0xBB, 0xEC, EdifierProtocol.CmdGetCapabilities, payload, checksumOk);

    [Fact]
    public void Every_speaker_is_asked_for_its_features_first_and_for_nothing_only_some_have()
    {
        Assert.Equal(EdifierProtocol.CmdGetCapabilities, EdifierProtocol.ConnectQueries[0]);
        // After it, exactly what the app asked before it knew the MR5BT.
        Assert.Equal([0xC6, 0xC9, 0x43, 0xB1], EdifierProtocol.ConnectQueries.Skip(1));
        Assert.Empty(EdifierProtocol.ConnectQueries.Intersect(FeatureOnlyQueries));
    }

    [Fact]
    public void No_features_reply_asks_for_no_feature() =>
        Assert.Empty(EdifierProtocol.FeatureQueries(null));

    /// <summary>Every bit set, so only the length can gate the features off.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(22)]
    [InlineData(23)]
    public void A_short_features_reply_is_not_understood(int length)
    {
        var payload = Enumerable.Repeat((byte)0xFF, length).ToArray();
        Assert.False(EdifierProtocol.TryDecodeCapabilities(CapabilitiesReply(payload), out var caps));
        Assert.Null(caps);
        Assert.Empty(EdifierProtocol.FeatureQueries(caps));
    }

    [Fact]
    public void A_damaged_features_reply_is_not_understood() =>
        Assert.False(EdifierProtocol.TryDecodeCapabilities(
            CapabilitiesReply(Enumerable.Repeat((byte)0xFF, 29).ToArray(), checksumOk: false), out _));

    /// <summary>
    /// Made up: as long as the MR4.5's reply, with none of the feature bits set.
    /// </summary>
    [Fact]
    public void A_speaker_that_reports_no_features_is_asked_for_none()
    {
        Assert.True(EdifierProtocol.TryDecodeCapabilities(CapabilitiesReply(new byte[29]), out var caps));
        Assert.Equal(new EdifierProtocol.DeviceCapabilities(false, false, false, false, false, false), caps);
        Assert.Empty(EdifierProtocol.FeatureQueries(caps));
    }

    [Theory]
    [InlineData(20, 0x04, 0x68)]
    [InlineData(21, 0x20, 0x86)]
    [InlineData(22, 0x01, 0x91)]
    [InlineData(23, 0x80, 0xBB)]
    public void Each_feature_bit_asks_only_for_its_own_feature(int index, byte bit, byte query)
    {
        var payload = new byte[EdifierProtocol.MinCapabilityBytes];
        payload[index] = bit;
        Assert.True(EdifierProtocol.TryDecodeCapabilities(CapabilitiesReply(payload), out var caps));
        Assert.Equal([query], EdifierProtocol.FeatureQueries(caps));
    }

    /// <summary>Real replies: MR5 from Edifier-IR-remote, M90 from edifier-speakers-ble.</summary>
    [Theory]
    [InlineData("00 00 01 05 01 01 01 00 00 00 01 01 0A 1E 01 00 00 20 04 02 04 20 41 91 00 04")]
    [InlineData("00 00 01 04 01 01 00 00 00 02 01 01 0A 48 00 00 00 20 00 03 84 20 41 91 00 00 20 00 10")]
    public void Mr5_and_m90_report_every_feature(string payload)
    {
        Assert.True(EdifierProtocol.TryDecodeCapabilities(CapabilitiesReply(Bytes(payload)), out var caps));
        Assert.Equal(new EdifierProtocol.DeviceCapabilities(true, true, true, true, true, true), caps);
    }

    /// <summary>A real reply from edifier-speakers-ble, too short to hold every bit.</summary>
    [Fact]
    public void M60_features_reply_is_not_understood() =>
        Assert.False(EdifierProtocol.TryDecodeCapabilities(CapabilitiesReply(Bytes(
            "00 00 01 04 01 01 01 00 00 00 01 01 0A 13 01 00 00 20 04 03 04 30")), out _));

    /// <summary>The MR5BT acknowledges a new name with a frame that starts with CC.</summary>
    [Fact]
    public void Mr5bt_rename_ack_decodes()
    {
        var ack = Assert.Single(EdifierProtocol.ParseFrames(Bytes("CC EC CA 00 01 01 84")));
        Assert.True(ack.ChecksumOk);
        Assert.Equal(EdifierProtocol.CmdSetModelName, ack.Command);
        Assert.Equal([1], ack.Payload);
    }

    /// <summary>35 Hz, one of the steps between the named low cuts, read back from an MR5BT.</summary>
    [Fact]
    public void Mr5bt_low_cut_between_the_named_ones_decodes()
    {
        var reply = Assert.Single(EdifierProtocol.ParseFrames(Bytes("BB EC D5 00 07 02 02 00 23 03 04 01 B2")));
        Assert.True(EdifierProtocol.TryDecodeSoundMode(reply, out var state));
        Assert.True(EdifierProtocol.TryDecodeRoomTuning(state, out var room));
        Assert.Equal(new EdifierProtocol.RoomTuning(35, 3, 4, true), room);
    }

    [Fact]
    public void Mr5bt_is_asked_for_all_four_features()
    {
        var reply = Assert.Single(EdifierProtocol.ParseFrames(Bytes(
            "BB EC D8 00 1A 00 00 01 05 01 01 01 00 00 00 01 01 0A 1E 01 00 00 20 00 02 04 20 41 90 00 04 E8")));
        Assert.True(EdifierProtocol.TryDecodeCapabilities(reply, out var caps));
        Assert.Equal(FeatureOnlyQueries.Order(), EdifierProtocol.FeatureQueries(caps).Order());
    }

    [Fact]
    public void Mr3_uses_its_own_control_service() =>
        Assert.Equal(new Guid("4809f301-1a48-11e9-ab14-d663bd873d93"),
            EdifierProtocol.Models.Single(m => m.Name == "MR3").ServiceUuid);

    [Fact]
    public void Advertisement_matches_on_known_uuid() =>
        Assert.True(EdifierProtocol.IsControlAdvertisement(
            [new Guid("00006303-0000-1000-8000-00805f9b34fb")], null, []));

    [Fact]
    public void Advertisement_matches_on_name_plus_edifier_manufacturer() =>
        Assert.True(EdifierProtocol.IsControlAdvertisement([], "EDIFIER BLE", [0x07E0]));

    [Theory]
    [InlineData("EDIFIER BLE", (ushort)0x004C)]
    [InlineData("EDIFIER MR3", (ushort)0x07E0)]
    [InlineData(null, (ushort)0x07E0)]
    public void Other_advertisements_are_ignored(string? name, ushort companyId) =>
        Assert.False(EdifierProtocol.IsControlAdvertisement([Guid.NewGuid()], name, [companyId]));
}
