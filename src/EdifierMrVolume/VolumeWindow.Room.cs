using EdifierMrVolume.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Windows.UI;

namespace EdifierMrVolume;

/// <summary>
/// Acoustic tuning: the three named bass choices, the exact low cutoff behind Advanced (20–100 Hz
/// in 5 Hz steps, 4 roll-off slopes, curve preview and reset), Acoustic Space (0 to −4 dB), and
/// Desktop Control. A low cutoff that is none of the named choices shows as Custom.
/// </summary>
public sealed partial class VolumeWindow
{
    private bool _updatingRoom;
    /// <summary>Tuning this app asked for and the speaker hasn't reported yet; shown meanwhile.</summary>
    private EdifierProtocol.RoomTuning? _roomTarget;
    private long _roomTargetUntil;
    private const int RoomTargetMs = 5_000;
    private Microsoft.UI.Dispatching.DispatcherQueueTimer? _roomTargetTimer;
    private EdifierProtocol.RoomTuning? _shownRoom;

    /// <summary>Shows the speaker's room tuning; disabled (and says why) until it is known.</summary>
    private void UpdateRoom(EdifierProtocol.SoundState? sound)
    {
        EdifierProtocol.RoomTuning? tuning = null;
        if (sound is not null && EdifierProtocol.TryDecodeRoomTuning(sound, out var decoded)) tuning = decoded;
        var usable = tuning is not null;
        BassCard.IsEnabled = usable;
        LowCutCard.IsEnabled = usable;
        WallCard.IsEnabled = usable;
        DeskCard.IsEnabled = usable;
        RoomExpander.Description = usable ? Strings.RoomDesc
            : sound is null ? Strings.NotConnectedYet
            : Strings.RoomUnknown;
        if (tuning is null)
        {
            _roomTarget = null;
            _shownRoom = null;
            return;
        }
        if (_roomTarget is not null)
        {
            if (tuning != _roomTarget && Environment.TickCount64 < _roomTargetUntil) return;
            _roomTarget = null;
        }
        ShowRoom(tuning);
    }

    private void ShowRoom(EdifierProtocol.RoomTuning tuning)
    {
        _shownRoom = tuning;
        _updatingRoom = true;
        try
        {
            // Quick bass preset dropdown (shows matching preset, or "Custom" placeholder)
            var bass = RoomPresets.MatchBass(tuning);
            var index = bass is null ? -1 : RoomPresets.Bass.ToList().IndexOf(bass);
            if (BassBox.SelectedIndex != index) BassBox.SelectedIndex = index;
            BassCard.Description = Strings.BassNumbers(tuning);

            // Fine Low Cutoff controls, in the Advanced fold
            if (LowCutFreqSlider.Value != tuning.LowCutHz) LowCutFreqSlider.Value = tuning.LowCutHz;
            LowCutFreqText.Text = Strings.LowCutFreqLabel(tuning.LowCutHz);
            UpdateLowCutSteps(tuning.LowCutHz);

            if (LowCutSlopeSlider.Value != tuning.Slope) LowCutSlopeSlider.Value = tuning.Slope;
            LowCutSlopeText.Text = Strings.LowCutSlopeLabel(tuning.SlopeDbPerOctave);
            DrawLowCutCurve(tuning.LowCutHz, tuning.SlopeDbPerOctave);

            // Acoustic Space (0 to -4 dB)
            if (WallSlider.Value != tuning.Space) WallSlider.Value = tuning.Space;
            WallNumbers.Text = RoomPresets.SpaceNumbers(tuning.Space);

            // Desktop Control
            if (DeskSwitch.IsOn != tuning.Desktop) DeskSwitch.IsOn = tuning.Desktop;
        }
        finally
        {
            _updatingRoom = false;
        }
    }

    /// <summary>
    /// Off at the end of the range, but not while it has the focus: WinUI would move the focus to
    /// the next control, and the next key press would work that one. Checked again on leaving.
    /// </summary>
    private void UpdateLowCutSteps(int hz)
    {
        LowCutMinusButton.IsEnabled = hz > EdifierProtocol.RoomTuning.MinLowCutHz || LowCutMinusButton.FocusState != FocusState.Unfocused;
        LowCutPlusButton.IsEnabled = hz < EdifierProtocol.RoomTuning.MaxLowCutHz || LowCutPlusButton.FocusState != FocusState.Unfocused;
    }

    private void LowCutStep_LostFocus(object sender, RoutedEventArgs e)
    {
        if (_built && _shownRoom is { } room) UpdateLowCutSteps(room.LowCutHz);
    }

    private void LowCutCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        var t = _shownRoom ?? new EdifierProtocol.RoomTuning(20, 3, 0, false);
        DrawLowCutCurve(t.LowCutHz, t.SlopeDbPerOctave);
    }

    /// <summary>Draws a clean high-pass roll-off curve (0 to 110 Hz, 0 to −28 dB) on LowCutCanvas.</summary>
    private void DrawLowCutCurve(int cutoffHz, int slopeDbPerOct)
    {
        if (LowCutCanvas is null) return;
        var w = LowCutCanvas.ActualWidth;
        var h = LowCutCanvas.ActualHeight;
        if (w < 40 || h < 40) return;

        // The app's own colours, or in a contrast theme the theme's: solid ones, and no shading.
        var contrast = NativeTheme.HighContrastOn();
        var label = contrast ? ContrastColor(NativeTheme.ColorWindowText)
            : ((SolidColorBrush)Application.Current.Resources["TextFillColorSecondaryBrush"]).Color;
        var grid = contrast ? label : Color.FromArgb(45, 136, 136, 136);
        var accent = contrast ? ContrastColor(NativeTheme.ColorHighlight) : Color.FromArgb(255, 200, 95, 72);

        // Every knob step comes through here too: draw only what changed.
        var drawing = (cutoffHz, slopeDbPerOct, w, h, contrast, label, accent);
        if (drawing == _lowCutDrawing) return;
        _lowCutDrawing = drawing;
        LowCutCanvas.Children.Clear();

        const double padL = 28, padR = 10, padT = 16, padB = 10;
        var plotW = w - padL - padR;
        var plotH = h - padT - padB;
        if (plotW <= 10 || plotH <= 10) return;

        const double minF = 0.0, maxF = 110.0;
        const double maxDb = 0.0, minDb = -28.0;
        double X(double f) => padL + (f - minF) / (maxF - minF) * plotW;
        double Y(double db) => padT + (maxDb - db) / (maxDb - minDb) * plotH;

        var gridBrush = new SolidColorBrush(grid);
        var labelBrush = new SolidColorBrush(label);
        var curveBrush = new SolidColorBrush(accent);
        var fillBrush = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(0, 1),
            GradientStops =
            {
                new GradientStop { Offset = 0, Color = Color.FromArgb(80, accent.R, accent.G, accent.B) },
                new GradientStop { Offset = 1, Color = Color.FromArgb(12, accent.R, accent.G, accent.B) },
            },
        };

        // Horizontal dB grid lines & labels (0, -6, -12, -18, -24)
        foreach (var db in new[] { 0, -6, -12, -18, -24 })
        {
            var y = Y(db);
            LowCutCanvas.Children.Add(new Line
            {
                X1 = padL,
                X2 = w - padR,
                Y1 = y,
                Y2 = y,
                Stroke = gridBrush,
                StrokeThickness = 1,
                StrokeDashArray = db == 0 ? null : new DoubleCollection { 2, 3 },
            });
            var tb = new TextBlock { Text = db.ToString(), FontSize = 9, Foreground = labelBrush };
            AddLabel(tb, 0, y - 6);
        }

        // Vertical frequency grid lines & labels (20, 40, 60, 80, 100 Hz)
        foreach (var f in new[] { 20, 40, 60, 80, 100 })
        {
            var x = X(f);
            LowCutCanvas.Children.Add(new Line
            {
                X1 = x,
                X2 = x,
                Y1 = padT,
                Y2 = h - padB,
                Stroke = gridBrush,
                StrokeThickness = 1,
                StrokeDashArray = new DoubleCollection { 2, 3 },
            });
            var tb = new TextBlock { Text = f.ToString(), FontSize = 9, Foreground = labelBrush };
            AddLabel(tb, x - 8, 0);
        }

        var hzLabel = new TextBlock { Text = "Hz", FontSize = 9, Foreground = labelBrush };
        AddLabel(hzLabel, w - padR - 12, 0);

        // The picture says nothing the texts and sliders below it don't, so screen readers skip
        // its loose numbers.
        void AddLabel(TextBlock text, double left, double top)
        {
            AutomationProperties.SetAccessibilityView(text, AccessibilityView.Raw);
            Canvas.SetLeft(text, left);
            Canvas.SetTop(text, top);
            LowCutCanvas.Children.Add(text);
        }

        // Compute high-pass attenuation line below cutoffHz:
        // At f = cutoffHz, attenuation = 0 dB; at f = cutoffHz / 2, attenuation = -slopeDbPerOct.
        var halfOctaveF = cutoffHz / 2.0;
        var halfOctaveDb = -slopeDbPerOct;
        // Find where the slope hits bottom of chart (minDb)
        double bottomF = cutoffHz * Math.Pow(2.0, minDb / slopeDbPerOct);
        bottomF = Math.Clamp(bottomF, minF, cutoffHz);

        var linePoints = new PointCollection();
        var areaPoints = new PointCollection();
        const int samples = 24;
        for (var i = 0; i <= samples; i++)
        {
            var f = bottomF + (cutoffHz - bottomF) * i / samples;
            var db = f <= 0.1 ? minDb : Math.Max(minDb, slopeDbPerOct * Math.Log2(f / cutoffHz));
            var pt = new Point(X(f), Y(db));
            linePoints.Add(pt);
            areaPoints.Add(pt);
        }
        // Flat passband from cutoffHz to maxF
        var flatEnd = new Point(X(maxF), Y(0));
        linePoints.Add(flatEnd);

        // Shaded roll-off wedge (matches ConneX visual)
        areaPoints.Add(new Point(X(cutoffHz), Y(minDb)));
        areaPoints.Add(new Point(X(bottomF), Y(minDb)));
        if (!contrast) LowCutCanvas.Children.Add(new Polygon { Points = areaPoints, Fill = fillBrush });

        // Curve stroke
        LowCutCanvas.Children.Add(new Polyline
        {
            Points = linePoints,
            Stroke = curveBrush,
            StrokeThickness = 2,
            StrokeLineJoin = PenLineJoin.Round,
        });

        // Cutoff marker dot at (halfOctaveF, -slopeDbPerOct)
        var dotX = X(halfOctaveF);
        var dotY = Y(Math.Max(minDb, halfOctaveDb));
        if (!contrast)
        {
            var halo = new Ellipse { Width = 14, Height = 14, Fill = new SolidColorBrush(Color.FromArgb(70, accent.R, accent.G, accent.B)) };
            Canvas.SetLeft(halo, dotX - 7);
            Canvas.SetTop(halo, dotY - 7);
            LowCutCanvas.Children.Add(halo);
        }

        var dot = new Ellipse { Width = 6, Height = 6, Fill = curveBrush };
        Canvas.SetLeft(dot, dotX - 3);
        Canvas.SetTop(dot, dotY - 3);
        LowCutCanvas.Children.Add(dot);
    }

    /// <summary>What <see cref="LowCutCanvas"/> shows now.</summary>
    private (int, int, double, double, bool, Color, Color)? _lowCutDrawing;

    private static Color ContrastColor(int index)
    {
        var c = NativeTheme.SystemColor(index);
        return Color.FromArgb(255, c.R, c.G, c.B);
    }

    private void BassBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_built || _updatingRoom) return;
        var index = BassBox.SelectedIndex;
        if (index < 0 || index >= RoomPresets.Bass.Count) return;
        var bass = RoomPresets.Bass[index];
        SetRoomValues(lowCutHz: bass.LowCutHz, slope: bass.Slope);
    }

    private void LowCutFreqSlider_ValueChanged(object sender, RangeBaseValueChangedEventArgs e)
    {
        // Also raised while the panel is being built: Minimum 20 moves the value off 0.
        if (!_built || _updatingRoom) return;
        var hz = SnapLowCut((int)Math.Round(e.NewValue));
        LowCutFreqText.Text = Strings.LowCutFreqLabel(hz);
        SetRoomValues(lowCutHz: hz);
    }

    private void LowCutMinusButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_built || _shownRoom is not { } current) return;
        var next = Math.Max(EdifierProtocol.RoomTuning.MinLowCutHz, current.LowCutHz - EdifierProtocol.RoomTuning.LowCutStepHz);
        SetRoomValues(lowCutHz: next);
    }

    private void LowCutPlusButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_built || _shownRoom is not { } current) return;
        var next = Math.Min(EdifierProtocol.RoomTuning.MaxLowCutHz, current.LowCutHz + EdifierProtocol.RoomTuning.LowCutStepHz);
        SetRoomValues(lowCutHz: next);
    }

    private void LowCutSlopeSlider_ValueChanged(object sender, RangeBaseValueChangedEventArgs e)
    {
        if (!_built || _updatingRoom) return;
        var slope = Math.Clamp((int)Math.Round(e.NewValue), 0, EdifierProtocol.RoomTuning.MaxSlope);
        LowCutSlopeText.Text = Strings.LowCutSlopeLabel(6 * (slope + 1));
        SetRoomValues(slope: slope);
    }

    private void LowCutResetButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_built) return;
        // Matches ConneX App default: 20 Hz, -24 dB/Octave (slope index 3)
        SetRoomValues(lowCutHz: 20, slope: 3);
    }

    private void WallSlider_ValueChanged(object sender, RangeBaseValueChangedEventArgs e)
    {
        if (!_built || _updatingRoom) return;
        SetRoomValues(space: Math.Clamp((int)Math.Round(e.NewValue), 0, EdifierProtocol.RoomTuning.MaxSpace));
    }

    private void DeskSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        if (!_built || _updatingRoom) return;
        SetRoomValues(desk: DeskSwitch.IsOn);
    }

    private static int SnapLowCut(int hz)
    {
        var clamped = Math.Clamp(hz, EdifierProtocol.RoomTuning.MinLowCutHz, EdifierProtocol.RoomTuning.MaxLowCutHz);
        var step = EdifierProtocol.RoomTuning.LowCutStepHz;
        return (int)Math.Round(clamped / (double)step) * step;
    }

    /// <summary>Room tuning from an MCP app: null values stay as they are. Returns null on success or an error string.</summary>
    internal string? SetRoom(int? space, string? bassName, bool? desk, int? lowCutHz = null, int? slopeDb = null)
    {
        var bass = bassName is null ? null : RoomPresets.Bass.FirstOrDefault(b => b.Name == bassName);
        if (bassName is not null && bass is null) return $"Unknown bass. Use one of: {string.Join(", ", RoomPresets.Bass.Select(b => b.Name))}.";
        if (space is < 0 or > 4) return "position goes from 0 (middle of the room) to 4 (in a corner).";
        if (lowCutHz is { } hz && (hz < 20 || hz > 100 || hz % 5 != 0)) return "low_cut_hz must be 20 to 100 in steps of 5.";
        int? slopeIdx = null;
        if (slopeDb is { } s)
        {
            slopeIdx = s switch { 6 => 0, 12 => 1, 18 => 2, 24 => 3, _ => -1 };
            if (slopeIdx < 0) return "slope must be 6, 12, 18 or 24 (dB per octave).";
        }
        if (bass is not null && RoomPresets.Conflict(bass, lowCutHz, slopeDb) is { } conflict) return conflict;
        var targetHz = lowCutHz ?? bass?.LowCutHz;
        var targetSlope = slopeIdx ?? bass?.Slope;
        return SetRoomValues(targetHz, targetSlope, space, desk) ? null : "The speaker hasn't reported a room setting this app knows.";
    }

    /// <summary>Sends the room tuning with these values changed; false if the speaker's isn't known.</summary>
    private bool SetRoomValues(int? lowCutHz = null, int? slope = null, int? space = null, bool? desk = null)
    {
        if (_speaker.SoundMode is not { } sound || !EdifierProtocol.TryDecodeRoomTuning(sound, out var current)) return false;
        var shown = _roomTarget ?? current;
        var wanted = new EdifierProtocol.RoomTuning(
            lowCutHz ?? shown.LowCutHz,
            slope ?? shown.Slope,
            space ?? shown.Space,
            desk ?? shown.Desktop);
        if (!wanted.IsValid) return false;
        if (wanted == shown) return true;
        if (!_speaker.RequestRoomTuning(wanted)) return false;
        _roomTarget = wanted;
        _roomTargetUntil = Environment.TickCount64 + RoomTargetMs;
        ShowRoom(wanted);
        // If the speaker never reports it, show what it does have, so it can be chosen again.
        Restart(ref _roomTargetTimer, RoomTargetMs, () => UpdateRoom(_speaker.State == SpeakerState.Connected ? _speaker.SoundMode : null));
        Log.Write($"Room -> {wanted.LowCutHz} Hz / -{wanted.SlopeDbPerOctave} dB/oct, space {wanted.Space}, desk {(wanted.Desktop ? "on" : "off")}");
        return true;
    }
}
