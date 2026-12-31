using EdifierMrVolume.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace EdifierMrVolume;

/// <summary>The equalizer settings: presets, the nine bands, and a flat reset that can be undone.</summary>
public sealed partial class VolumeWindow
{
    private readonly List<(Slider Slider, TextBlock Value)> _bandRows = [];
    private TextBlock? _eqCutLabel;
    private TextBlock? _eqBoostLabel;
    private int _eqRange = 6;
    private bool _updatingEq;
    /// <summary>Steps this app asked for and the speaker hasn't reported yet; shown meanwhile.</summary>
    private int[]? _eqTarget;
    private long _eqTargetUntil;
    private const int EqTargetMs = 10_000;
    private Microsoft.UI.Dispatching.DispatcherQueueTimer? _eqTargetTimer;
    private byte? _eqBaseTarget;
    private long _eqBaseTargetUntil;
    private const int EqBaseTargetMs = 3_000;
    private Microsoft.UI.Dispatching.DispatcherQueueTimer? _eqBaseTargetTimer;
    /// <summary>
    /// Your curve from before Reset flat, while Undo can put it back: until the next change to the
    /// equalizer (see <see cref="ApplyEq"/>) or until the panel closes. Null otherwise.
    /// </summary>
    private int[]? _eqBeforeReset;

    private void RefreshEqScaleLabels()
    {
        if (_eqCutLabel is not null) _eqCutLabel.Text = Strings.EqCut(StepsLabel(-_eqRange));
        if (_eqBoostLabel is not null) _eqBoostLabel.Text = Strings.EqBoost(StepsLabel(_eqRange));
    }

    private void UpdateEqualizer(EdifierProtocol.EqCurve? eq)
    {
        var usable = eq is not null;
        PresetBox.IsEnabled = usable;
        EqExpander.Description = usable ? Strings.EqDesc : Strings.NotConnectedYet;
        if (eq is null)
        {
            ShowCard(EqBaseCard, true);
            EqBaseCard.IsEnabled = false;
            EqBandsCard.IsEnabled = false;
            _eqTarget = null;
            _eqBaseTarget = null;
            UpdateEqResetButton();
            return;
        }

        var baseKnown = EdifierProtocol.IsEqBaseMode(eq.Slot);
        ShowCard(EqBaseCard, baseKnown);
        EqBaseCard.IsEnabled = baseKnown;
        var shownBase = eq.Slot;
        if (_eqBaseTarget is { } targetBase)
        {
            if (eq.Slot != targetBase && Environment.TickCount64 < _eqBaseTargetUntil) shownBase = targetBase;
            else _eqBaseTarget = null;
        }
        ShowEqBase(baseKnown ? shownBase : -1);

        BuildBandRows(eq);

        // While our own change is on its way, keep showing it: a reading from halfway through
        // must neither move the sliders back nor be taken as the user's Custom curve.
        var steps = eq.Steps;
        if (_eqTarget is not null)
        {
            if (!steps.SequenceEqual(_eqTarget) && Environment.TickCount64 < _eqTargetUntil) return;
            _eqTarget = null;
        }
        // A change that stopped halfway: show what the speaker has, keep the user's own curve and
        // the undo, and with a preset show no choice, so that any can be chosen again.
        if (EqPresets.StoppedHalfway(_settings.EqUnfinished, steps))
        {
            ShowEq(_settings.EqChoice == EqPresets.CustomName ? EqPresets.CustomName : null, steps);
            return;
        }
        // The speaker has another curve than the reset one: nothing left to undo.
        if (steps.Any(s => s != 0)) _eqBeforeReset = null;

        // Which choice the curve is, and the user's own curve to keep (see EqPresets.Resolve).
        var (choice, custom) = EqPresets.Resolve(_settings.EqChoice, _settings.CustomEq, eq);
        var customChanged = !ReferenceEquals(custom, _settings.CustomEq)
            && !(custom is not null && _settings.CustomEq is not null && custom.SequenceEqual(_settings.CustomEq));
        if (choice != _settings.EqChoice || customChanged || _settings.EqUnfinished is not null)
        {
            _settings.EqUnfinished = null;
            _settings.EqChoice = choice;
            _settings.CustomEq = custom;
            _settings.Save();
        }
        ShowEq(choice, steps);
    }

    private static int ChoiceIndex(string choice)
    {
        for (var i = 0; i < EqPresets.All.Count; i++)
            if (EqPresets.All[i].Name == choice) return i;
        return EqPresets.All.Count; // Custom
    }

    private static string ChoiceAt(int index) =>
        index >= 0 && index < EqPresets.All.Count ? EqPresets.All[index].Name : EqPresets.CustomName;

    /// <summary>
    /// Shows a choice and curve without sending anything to the speaker. The bands can be moved
    /// only for Your curve, so a preset can't overwrite it by accident. Null: no choice, because
    /// a preset stopped halfway.
    /// </summary>
    private void ShowEq(string? choice, int[] steps)
    {
        _updatingEq = true;
        try
        {
            var idx = choice is null ? -1 : ChoiceIndex(choice);
            if (PresetBox.SelectedIndex != idx) PresetBox.SelectedIndex = idx;
            PresetBox.PlaceholderText = choice is null ? Strings.EqStoppedHalfway : "";
            var own = choice == EqPresets.CustomName;
            EqBandsCard.IsEnabled = own;
            EqBandsCard.Description = own ? null! : Strings.EqBandsLocked;
            for (var i = 0; i < _bandRows.Count && i < steps.Length; i++)
            {
                _bandRows[i].Slider.Value = steps[i];
                _bandRows[i].Value.Text = StepsLabel(steps[i]);
            }
            UpdateEqResetButton();
            // Short, with the curve's name on its own line.
            ToolTipService.SetToolTip(ModeCustom, choice is null ? Strings.ModeCustomTip
                : Strings.ModeCustomTipCurve(Strings.EqChoiceDisplay(choice)));
        }
        finally
        {
            _updatingEq = false;
        }
    }

    /// <summary>Reset flat for a curve that isn't flat yet; Undo right after a reset.</summary>
    private void UpdateEqResetButton()
    {
        EqResetButton.Content = _eqBeforeReset is null ? Strings.EqReset : Strings.EqUndo;
        EqResetButton.IsEnabled = EqBandsCard.IsEnabled
            && (_eqBeforeReset is not null || _bandRows.Any(r => (int)Math.Round(r.Slider.Value) != 0));
    }

    /// <summary>The panel closed: the button is Reset flat again the next time it opens.</summary>
    private void ForgetEqUndo()
    {
        if (_eqBeforeReset is null) return;
        _eqBeforeReset = null;
        UpdateEqResetButton();
    }

    /// <summary>A scale row, then one row per band the speaker reports: frequency, slider, steps.</summary>
    private void BuildBandRows(EdifierProtocol.EqCurve eq)
    {
        if (_bandRows.Count == eq.Bands.Count) return;
        _eqRange = eq.Range;
        EqBandsGrid.Children.Clear();
        EqBandsGrid.RowDefinitions.Clear();
        _bandRows.Clear();
        var caption = (Style)Application.Current.Resources["CaptionTextBlockStyle"];

        // Where flat is, and which way is a cut.
        EqBandsGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var scale = new Grid();
        _eqCutLabel = new TextBlock { Text = Strings.EqCut(StepsLabel(-eq.Range)), Style = caption };
        _eqBoostLabel = new TextBlock { Text = Strings.EqBoost(StepsLabel(eq.Range)), Style = caption, HorizontalAlignment = HorizontalAlignment.Right };
        scale.Children.Add(_eqCutLabel);
        scale.Children.Add(new TextBlock { Text = "0", Style = caption, HorizontalAlignment = HorizontalAlignment.Center });
        scale.Children.Add(_eqBoostLabel);
        // Each text by itself: hiding the grid from screen readers doesn't hide what is in it.
        foreach (var text in scale.Children) AutomationProperties.SetAccessibilityView(text, AccessibilityView.Raw);
        Grid.SetColumn(scale, 1);
        EqBandsGrid.Children.Add(scale);

        for (var i = 0; i < eq.Bands.Count; i++)
        {
            var row = i + 1;
            EqBandsGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var name = FrequencyLabel(eq.Bands[i].Frequency);
            var label = new TextBlock { Text = name, Style = caption, VerticalAlignment = VerticalAlignment.Center };
            var slider = new Slider
            {
                Minimum = -eq.Range,
                Maximum = eq.Range,
                StepFrequency = 1,
                SmallChange = 1,
                LargeChange = 2,
                TickFrequency = 1,
                TickPlacement = TickPlacement.Inline,
                SnapsTo = SliderSnapsTo.StepValues,
                VerticalAlignment = VerticalAlignment.Center,
                Tag = i,
            };
            AutomationProperties.SetName(slider, name);
            AutomationProperties.SetAutomationId(slider, $"EqBand{i}");
            slider.ValueChanged += EqSlider_ValueChanged;
            var value = new TextBlock
            {
                Style = caption,
                TextAlignment = TextAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
            };
            Grid.SetRow(label, row);
            Grid.SetRow(slider, row);
            Grid.SetColumn(slider, 1);
            Grid.SetRow(value, row);
            Grid.SetColumn(value, 2);
            EqBandsGrid.Children.Add(label);
            EqBandsGrid.Children.Add(slider);
            EqBandsGrid.Children.Add(value);
            _bandRows.Add((slider, value));
        }
    }

    private static string FrequencyLabel(int hz) => hz >= 1000 ? $"{hz / 1000.0:0.#} kHz" : $"{hz} Hz";

    // A real minus sign, as Windows' own number displays use.
    private static string StepsLabel(int steps) => steps switch { > 0 => $"+{steps}", < 0 => $"−{-steps}", _ => "0" };

    private void PresetBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_built || _updatingEq || PresetBox.SelectedIndex < 0) return;
        SelectEqualizer(ChoiceAt(PresetBox.SelectedIndex));
    }

    private void EqBaseBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_built || _updatingEq || EqBaseBox.SelectedIndex is < 0 or > 1) return;
        SelectEqualizerBase((byte)EqBaseBox.SelectedIndex);
    }

    private void ShowEqBase(int index)
    {
        if (EqBaseBox.SelectedIndex == index) return;
        _updatingEq = true;
        try
        {
            EqBaseBox.SelectedIndex = index;
        }
        finally
        {
            _updatingEq = false;
        }
    }

    /// <summary>Switches the equalizer's base sound profile (0 = Monitor, 1 = Music); null, or why not.</summary>
    internal string? SelectEqualizerBase(byte baseMode)
    {
        if (_speaker.Equalizer is not { } eq) return "The speaker hasn't reported its equalizer yet.";
        if (!EdifierProtocol.IsEqBaseMode(eq.Slot)) return "The speaker reported an unknown equalizer base sound.";
        if (!EdifierProtocol.IsEqBaseMode(baseMode)) return "Unknown base sound. Use Monitor or Music.";
        Log.Write($"Equalizer base -> {EdifierProtocol.SoundModeNames[baseMode]}");
        _eqBaseTarget = baseMode;
        _eqBaseTargetUntil = Environment.TickCount64 + EqBaseTargetMs;
        ShowEqBase(baseMode);
        _speaker.RequestEqualizerBase(baseMode);
        Restart(ref _eqBaseTargetTimer, EqBaseTargetMs, () => UpdateEqualizer(_speaker.State == SpeakerState.Connected ? _speaker.Equalizer : null));
        if (_speaker.SoundMode is { Mode: not 2 }) _speaker.RequestSoundMode(2);
        return null;
    }

    private void EqResetButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_built || _speaker.Equalizer is not { } eq) return;
        if (_eqBeforeReset is { } before)
        {
            SetCustomEqualizer(before);
            return;
        }
        SetCustomEqualizer(new int[eq.Bands.Count], undo: _eqTarget ?? eq.Steps);
    }

    /// <summary>
    /// A preset, or "Custom" for the user's own curve: from the list, or from an MCP app. A
    /// preset leaves the user's own curve saved.
    /// </summary>
    /// <returns>The steps asked for, or null when the speaker hasn't reported its equalizer.</returns>
    internal int[]? SelectEqualizer(string choice)
    {
        if (_speaker.Equalizer is not { } eq) return null;
        var steps = EqPresets.Find(choice) is { } preset ? preset.StepsFor(eq)
            : _settings.CustomEq is { } custom && custom.Length == eq.Bands.Count ? custom
            : eq.Steps;
        _settings.EqChoice = choice;
        _settings.EqUnfinished = EqPresets.Started(_settings.EqUnfinished, eq.Steps, steps);
        _settings.Save();
        Log.Write($"Equalizer -> {EqPresets.Label(choice)}");
        ApplyEq(choice, steps);
        return steps;
    }

    /// <summary>A new curve for "Your curve", from an MCP app or a reset; null, or why not.</summary>
    /// <param name="baseMode">The base sound to set with it, or null to keep the speaker's.</param>
    /// <param name="undo">The curve Undo puts back after a reset.</param>
    internal string? SetCustomEqualizer(int[] steps, byte? baseMode = null, int[]? undo = null)
    {
        if (_speaker.Equalizer is not { } eq) return "The speaker hasn't reported its equalizer yet.";
        if (steps.Length != eq.Bands.Count) return $"Give {eq.Bands.Count} steps, one per band.";
        if (steps.Any(s => s < -eq.Range || s > eq.Range)) return $"Each step must be between -{eq.Range} and {eq.Range}.";
        // After the checks above: a curve that is refused changes nothing, the base sound included.
        if (baseMode is { } b && SelectEqualizerBase(b) is { } problem) return problem;
        _settings.EqChoice = EqPresets.CustomName;
        _settings.CustomEq = steps;
        _settings.EqUnfinished = EqPresets.Started(_settings.EqUnfinished, eq.Steps, steps);
        _settings.Save();
        Log.Write($"Equalizer -> {EqPresets.CustomLabel} {string.Join(" ", steps)}");
        ApplyEq(EqPresets.CustomName, steps, undo);
        return null;
    }

    private void EqSlider_ValueChanged(object sender, RangeBaseValueChangedEventArgs e)
    {
        if (sender is not Slider { Tag: int band }) return;
        var step = (int)Math.Round(e.NewValue);
        _bandRows[band].Value.Text = StepsLabel(step);
        // Only Your curve's bands can be moved (they're locked on a preset).
        if (!_built || _updatingEq || _speaker.Equalizer is null || _settings.EqChoice != EqPresets.CustomName) return;
        var steps = _bandRows.Select(r => (int)Math.Round(r.Slider.Value)).ToArray();
        _settings.CustomEq = steps;
        _settings.EqUnfinished = null; // the user's own curve now, whatever stopped before
        ScheduleSave(); // a drag raises this for every step: write the file once it stops
        ApplyEq(EqPresets.CustomName, steps);
    }

    /// <summary>Sends a curve, shows it until the speaker reports it, and switches to Custom mode.</summary>
    private void ApplyEq(string choice, int[] steps, int[]? undo = null)
    {
        // Every change to the equalizer comes through here and ends the last undo. Set before
        // ShowEq: turning Reset flat off for a moment would move the keyboard focus away from it.
        _eqBeforeReset = undo;
        _eqTarget = steps;
        _eqTargetUntil = Environment.TickCount64 + EqTargetMs;
        ShowEq(choice, steps);
        _speaker.RequestEqualizer(steps);
        // If the speaker never reports it, show what it does have.
        Restart(ref _eqTargetTimer, EqTargetMs, () => UpdateEqualizer(_speaker.State == SpeakerState.Connected ? _speaker.Equalizer : null));
        if (_speaker.SoundMode is { Mode: not 2 }) _speaker.RequestSoundMode(2);
    }
}
