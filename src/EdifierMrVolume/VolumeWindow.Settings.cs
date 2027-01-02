using CommunityToolkit.WinUI.Controls;
using EdifierMrVolume.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace EdifierMrVolume;

/// <summary>The settings view: language, panel, volume, power and connection settings.</summary>
public sealed partial class VolumeWindow
{
    private void SettingsButton_Click(object sender, RoutedEventArgs e) => ShowSettingsView();

    private void BackButton_Click(object sender, RoutedEventArgs e) => ShowMainView();

    private void PopulateLocalizedCombos()
    {
        var prevLoading = _loadingSettings;
        var prevEq = _updatingEq;
        var prevRoom = _updatingRoom;
        var prevDevice = _updatingDevice;
        _loadingSettings = true;
        _updatingEq = true;
        _updatingRoom = true;
        _updatingDevice = true;
        try
        {
            LanguageBox.Items.Clear();
            foreach (var code in Strings.LanguageCodes)
                LanguageBox.Items.Add(Strings.LanguageChoiceLabel(code));
            LanguageBox.SelectedIndex = Math.Max(0, Array.IndexOf(Strings.LanguageCodes, _settings.Language));

            HotkeyKeysBox.Items.Clear();
            foreach (var choice in Hotkeys.ModifierChoices)
                HotkeyKeysBox.Items.Add(Strings.KeysDisplay(choice));
            HotkeyKeysBox.SelectedIndex = Math.Max(0, Array.IndexOf(Hotkeys.ModifierChoices, _settings.HotkeyModifiers));

            var eqIdx = PresetBox.SelectedIndex;
            PresetBox.Items.Clear();
            foreach (var preset in EqPresets.All)
                PresetBox.Items.Add(Strings.EqChoiceDisplay(preset.Name));
            PresetBox.Items.Add(Strings.EqChoiceDisplay(EqPresets.CustomName));
            if (eqIdx >= 0 && eqIdx < PresetBox.Items.Count) PresetBox.SelectedIndex = eqIdx;

            var eqBaseIdx = EqBaseBox.SelectedIndex;
            EqBaseBox.Items.Clear();
            EqBaseBox.Items.Add(Strings.ModeMonitor);
            EqBaseBox.Items.Add(Strings.ModeMusic);
            if (eqBaseIdx >= 0 && eqBaseIdx < EqBaseBox.Items.Count) EqBaseBox.SelectedIndex = eqBaseIdx;

            var bassIdx = BassBox.SelectedIndex;
            BassBox.Items.Clear();
            foreach (var choice in RoomPresets.Bass)
                BassBox.Items.Add(Strings.BassPresetDisplay(choice.Name));
            if (bassIdx >= 0 && bassIdx < BassBox.Items.Count) BassBox.SelectedIndex = bassIdx;

            var chIdx = ChannelBox.SelectedIndex;
            ChannelBox.Items.Clear();
            ChannelBox.Items.Add(Strings.ChannelRightMain);
            ChannelBox.Items.Add(Strings.ChannelLeftMain);
            if (chIdx >= 0 && chIdx < ChannelBox.Items.Count) ChannelBox.SelectedIndex = chIdx;

            var ldacIdx = LdacBox.SelectedIndex;
            LdacBox.Items.Clear();
            LdacBox.Items.Add(Strings.LdacOff);
            LdacBox.Items.Add(Strings.Ldac48k);
            LdacBox.Items.Add(Strings.Ldac96k);
            if (ldacIdx >= 0 && ldacIdx < LdacBox.Items.Count) LdacBox.SelectedIndex = ldacIdx;
        }
        finally
        {
            _loadingSettings = prevLoading;
            _updatingEq = prevEq;
            _updatingRoom = prevRoom;
            _updatingDevice = prevDevice;
        }
    }

    /// <summary>Updates all static and dynamic UI text to the currently selected language.</summary>
    internal void ApplyLanguage()
    {
        Title = Strings.WindowTitle;
        // Windows picks the font for Chinese characters by this, not by the text: without it, a
        // Japanese PC draws them in their Japanese form.
        Root.Language = Strings.Language;
        // The switches' own words follow Windows' language, not the app's.
        foreach (var toggle in (ToggleSwitch[])[ShowOnKnobSwitch, LimitSwitch, StartSwitch, HotkeysSwitch, DeskSwitch,
                     PromptToneSwitch, SleepOffSwitch, PowerSavingSwitch, ConnectSwitch, AutostartSwitch, McpSwitch])
        {
            toggle.OnContent = Strings.SwitchOn;
            toggle.OffContent = Strings.SwitchOff;
        }

        // Main panel
        ToolTipService.SetToolTip(PowerButton, Strings.TrayPowerOff);
        AutomationProperties.SetName(PowerButton, Strings.TrayPowerOff);
        ToolTipService.SetToolTip(SettingsButton, Strings.SettingsAndDiagnostics);
        AutomationProperties.SetName(SettingsButton, Strings.SettingsAndDiagnostics);

        FirstRunBar.Title = Strings.FirstRunTitle;
        FirstRunBar.Message = FirstRunMessage();
        TaskbarSettingsButton.Content = Strings.FirstRunAction;

        AutomationProperties.SetName(ModeBar, Strings.SoundMode);
        ModeMonitor.Content = Strings.ModeMonitor;
        ToolTipService.SetToolTip(ModeMonitor, Strings.ModeMonitorTip);
        ModeMusic.Content = Strings.ModeMusic;
        ToolTipService.SetToolTip(ModeMusic, Strings.ModeMusicTip);
        ModeCustom.Content = Strings.ModeCustom;
        ToolTipService.SetToolTip(ModeCustom, Strings.ModeCustomTip);

        ToolTipService.SetToolTip(MuteButton, Strings.Mute);
        AutomationProperties.SetName(MuteButton, Strings.Mute);
        AutomationProperties.SetName(VolumeSlider, Strings.SpeakerVolume);

        // Settings header & sections
        ToolTipService.SetToolTip(BackButton, Strings.Back);
        AutomationProperties.SetName(BackButton, Strings.BackToVolume);
        SettingsTitleText.Text = Strings.SettingsTitle;

        SectionPanelText.Text = Strings.SectionPanel;
        SectionVolumeText.Text = Strings.SectionVolume;
        SectionSoundText.Text = Strings.SectionSound;
        SectionSpeakerText.Text = Strings.SectionSpeaker;
        SectionPowerText.Text = Strings.SectionPower;
        SectionConnectionText.Text = Strings.SectionConnection;
        SectionAboutText.Text = Strings.SectionAbout;

        // Panel & Language
        LanguageCard.Header = Strings.LanguageHeader;
        LanguageCard.Description = Strings.LanguageDesc;
        AutomationProperties.SetName(LanguageBox, Strings.LanguageHeader);

        AutoOpenExpander.Header = Strings.AutoOpenHeader;
        AutoOpenExpander.Description = Strings.AutoOpenDesc;
        AutomationProperties.SetName(ShowOnKnobSwitch, Strings.AutoOpenHeader);
        HideAfterCard.Header = Strings.CloseAfterHeader;
        AutomationProperties.SetName(HideAfterChoice, Strings.CloseAfterHeader);
        HideAfter1.Content = Strings.SecondsShort(1);
        AutomationProperties.SetName(HideAfter1, Strings.SecondsAccessible(1));
        HideAfter2.Content = Strings.SecondsShort(2);
        AutomationProperties.SetName(HideAfter2, Strings.SecondsAccessible(2));
        HideAfter3.Content = Strings.SecondsShort(3);
        AutomationProperties.SetName(HideAfter3, Strings.SecondsAccessible(3));
        HideAfter5.Content = Strings.SecondsShort(5);
        AutomationProperties.SetName(HideAfter5, Strings.SecondsAccessible(5));

        // Volume
        LimitExpander.Header = Strings.VolumeLimitHeader;
        AutomationProperties.SetName(LimitSwitch, Strings.VolumeLimitHeader);
        LimitCard.Header = Strings.HighestLevelHeader;
        AutomationProperties.SetName(LimitSlider, Strings.HighestLevelHeader);
        LimitValue.Text = Strings.LevelOfMax(_settings.VolumeLimit, VolumeMax);

        StartExpander.Header = Strings.StartVolumeHeader;
        AutomationProperties.SetName(StartSwitch, Strings.StartVolumeHeader);
        StartCard.Header = Strings.LevelHeader;
        AutomationProperties.SetName(StartSlider, Strings.LevelName);
        StartValue.Text = Strings.LevelOfMax(_settings.StartVolume, VolumeMax);

        HotkeysExpander.Header = Strings.HotkeysHeader;
        AutomationProperties.SetName(HotkeysSwitch, Strings.HotkeysHeader);
        HotkeyKeysCard.Header = Strings.HoldKeysHeader;
        AutomationProperties.SetName(HotkeyKeysBox, Strings.HoldKeysName);

        // Equalizer
        EqExpander.Header = Strings.EqHeader;
        AutomationProperties.SetName(PresetBox, Strings.EqPresetName);
        EqBaseCard.Header = Strings.EqBaseHeader;
        EqBaseCard.Description = Strings.EqBaseDesc;
        AutomationProperties.SetName(EqBaseBox, Strings.EqBaseHeader);
        EqBandsCard.Header = Strings.EqBandsHeader;
        UpdateEqResetButton();
        RefreshEqScaleLabels();

        // Acoustic Tuning (Room)
        RoomExpander.Header = Strings.RoomHeader;
        BassCard.Header = Strings.BassPresetHeader;
        BassBox.PlaceholderText = Strings.BassPresetPlaceholder;
        AutomationProperties.SetName(BassBox, Strings.BassPresetHeader);
        LowCutExpander.Header = Strings.Advanced;
        AutomationProperties.SetName(LowCutExpander, Strings.Advanced); // see NameFoldsAndCards
        LowCutTitle.Text = Strings.LowCutHeader;
        LowCutDescription.Text = Strings.LowCutDesc;
        AutomationProperties.SetName(LowCutFreqSlider, Strings.LowCutFreqName);
        AutomationProperties.SetName(LowCutMinusButton, Strings.LowCutMinusName);
        AutomationProperties.SetName(LowCutPlusButton, Strings.LowCutPlusName);
        AutomationProperties.SetName(LowCutSlopeSlider, Strings.LowCutSlopeName);
        LowCutResetText.Text = Strings.LowCutReset;
        // A button whose content is a panel has no name of its own. The tooltip's text begins
        // with the visible one, so speech input finds it too.
        AutomationProperties.SetName(LowCutResetButton, Strings.LowCutResetTip);
        ToolTipService.SetToolTip(LowCutResetButton, Strings.LowCutResetTip);
        WallCard.Header = Strings.SpaceHeader;
        WallCard.Description = Strings.SpaceDesc;
        AutomationProperties.SetName(WallSlider, Strings.SpaceHeader);
        WallLeftText.Text = Strings.SpaceLeft;
        WallRightText.Text = Strings.SpaceRight;
        DeskCard.Header = Strings.DeskHeader;
        DeskCard.Description = Strings.DeskDesc;
        AutomationProperties.SetName(DeskSwitch, Strings.DeskHeader);

        // Speaker detail settings
        ChannelCard.Header = Strings.ChannelHeader;
        AutomationProperties.SetName(ChannelBox, Strings.ChannelHeader);
        LdacCard.Header = Strings.LdacHeader;
        AutomationProperties.SetName(LdacBox, Strings.LdacHeader);
        PromptToneCard.Header = Strings.PromptToneHeader;
        AutomationProperties.SetName(PromptToneSwitch, Strings.PromptToneHeader);
        RenameCard.Header = Strings.RenameHeader;
        RenameBox.PlaceholderText = Strings.RenamePlaceholder;
        RenameButton.Content = Strings.RenameSave;
        AutomationProperties.SetName(RenameBox, Strings.RenameHeader);

        // Power & Connection
        SleepOffCard.Header = Strings.SleepOffHeader;
        SleepOffCard.Description = Strings.SleepOffDesc;
        AutomationProperties.SetName(SleepOffSwitch, Strings.SleepOffHeader);
        PowerSavingCard.Header = Strings.PowerSavingHeader;
        AutomationProperties.SetName(PowerSavingSwitch, Strings.PowerSavingHeader);

        ConnectCard.Header = Strings.ConnectHeader;
        ConnectCard.Description = Strings.ConnectDesc;
        AutomationProperties.SetName(ConnectSwitch, Strings.ConnectHeader);
        AutostartCard.Header = Strings.AutostartHeader;
        AutomationProperties.SetName(AutostartSwitch, Strings.AutostartHeader);

        McpExpander.Header = Strings.McpHeader;
        AutomationProperties.SetName(McpSwitch, Strings.McpHeader);
        McpCommandCard.Header = Strings.McpCmdHeader;
        McpCopyButton.Content = Strings.Copy;
        AutomationProperties.SetName(McpCopyButton, Strings.CopyName);

        // Diagnostics & About
        DiagExpander.Header = Strings.DiagHeader;
        DiagStatusLabel.Text = Strings.DiagStatusLabel;
        DiagSpeakerLabel.Text = Strings.DiagSpeakerLabel;
        DiagFirmwareLabel.Text = Strings.DiagFirmwareLabel;
        DiagAddressLabel.Text = Strings.DiagAddressLabel;
        DiagDecodingLabel.Text = Strings.DiagDecodingLabel;
        DiagReconnectsLabel.Text = Strings.DiagReconnectsLabel;
        DiagErrorLabel.Text = Strings.DiagErrorLabel;
        ReconnectButton.Content = Strings.BtnReconnect;
        OpenLogButton.Content = Strings.DiagOpenLog;

        AboutGitHubCard.Header = Strings.AboutGitHub;
        AboutReportCard.Header = Strings.AboutReport;
        AboutUnofficialCard.Header = Strings.AboutUnofficialHeader;
        AboutUnofficialCard.Description = Strings.AboutUnofficialDesc;
        AboutExitCard.Header = Strings.AboutExit;
        ExitButton.Content = Strings.TrayExit;
        NameFoldsAndCards();

        // Re-populate localized combos & dynamic descriptions
        PopulateLocalizedCombos();
        SetHideAfterEnabled(_settings.ShowOnKnobTurn);
        SetLimitEnabled(_settings.VolumeLimitEnabled);
        SetStartEnabled(_settings.StartVolumeEnabled);
        SetHotkeysEnabled(_settings.HotkeysEnabled);
        SetMcpEnabled(_settings.McpEnabled);

        // Force dynamic bars/tooltips to re-render in new language
        _bar = null;
        _modeLight = int.MinValue;
        ShowModeLight(_shownMode);
        UpdateEqualizer(_speaker.State == SpeakerState.Connected ? _speaker.Equalizer : null);
        UpdateRoom(_speaker.State == SpeakerState.Connected ? _speaker.SoundMode : null);
        UpdateDeviceSettings(_speaker.State == SpeakerState.Connected);
        UpdatePowerSaving(_speaker.State == SpeakerState.Connected ? _speaker.PowerSaving : null);
        if (AppWindow.IsVisible) Place();
    }

    /// <summary>
    /// Names for screen readers that the toolkit takes from a heading only once, when a control is
    /// first shown: after a language switch they would stay in the old language. They are the name
    /// of a fold, and that of a card's content when it is a panel (a slider with its value). Any
    /// other content has a name of its own, set above.
    /// </summary>
    private void NameFoldsAndCards()
    {
        foreach (var fold in FoldsIn(SettingsContent))
        {
            if (fold.Header is string heading) AutomationProperties.SetName(fold, heading);
        }
        foreach (var card in CardsIn(SettingsContent))
        {
            if (card is { Header: string heading, Content: Panel content }) AutomationProperties.SetName(content, heading);
        }
    }

    private static IEnumerable<SettingsExpander> FoldsIn(Panel panel) =>
        panel.Children.OfType<SettingsExpander>().Concat(panel.Children.OfType<Panel>().SelectMany(FoldsIn));

    /// <summary>The cards on the page and those inside the folds.</summary>
    private static IEnumerable<SettingsCard> CardsIn(Panel panel) =>
        panel.Children.OfType<SettingsCard>()
            .Concat(panel.Children.OfType<Panel>().SelectMany(CardsIn))
            .Concat(panel.Children.OfType<SettingsExpander>().SelectMany(fold => fold.Items.OfType<SettingsCard>()));

    private void LoadSettingsIntoControls()
    {
        _loadingSettings = true;
        try
        {
            LanguageBox.SelectedIndex = Math.Max(0, Array.IndexOf(Strings.LanguageCodes, _settings.Language));

            ShowOnKnobSwitch.IsOn = _settings.ShowOnKnobTurn;
            HideAfterChoice.SelectedIndex = Math.Max(0, Array.IndexOf(AppSettings.HideChoices, _settings.HideAfterSeconds));
            SetHideAfterEnabled(_settings.ShowOnKnobTurn);

            LimitSwitch.IsOn = _settings.VolumeLimitEnabled;
            LimitSlider.Value = _settings.VolumeLimit;
            LimitValue.Text = Strings.LevelOfMax(_settings.VolumeLimit, VolumeMax);
            SetLimitEnabled(_settings.VolumeLimitEnabled);

            StartSwitch.IsOn = _settings.StartVolumeEnabled;
            StartSlider.Value = _settings.StartVolume;
            StartValue.Text = Strings.LevelOfMax(_settings.StartVolume, VolumeMax);
            SetStartEnabled(_settings.StartVolumeEnabled);

            HotkeysSwitch.IsOn = _settings.HotkeysEnabled;
            HotkeyKeysBox.SelectedIndex = Math.Max(0, Array.IndexOf(Hotkeys.ModifierChoices, _settings.HotkeyModifiers));
            SetHotkeysEnabled(_settings.HotkeysEnabled);

            SleepOffSwitch.IsOn = _settings.PowerOffOnSleep;

            McpSwitch.IsOn = _settings.McpEnabled;
            McpCommandText.Text = McpCommand;
            SetMcpEnabled(_settings.McpEnabled);
        }
        finally
        {
            _loadingSettings = false;
        }
    }

    private void LanguageBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var index = LanguageBox.SelectedIndex;
        if (_loadingSettings || index < 0 || index >= Strings.LanguageCodes.Length) return;
        var code = Strings.LanguageCodes[index];
        if (code == _settings.Language) return;
        _settings.Language = code;
        Strings.SetLanguage(code);
        ApplyLanguage();
        SaveSettings($"language = {code}");
    }

    private void SaveSettings(string what)
    {
        _settings.Save();
        _commands.SettingsChanged();
        Log.Write($"Setting: {what}");
    }

    private Microsoft.UI.Dispatching.DispatcherQueueTimer? _saveTimer;

    /// <summary>Saves the settings a moment after the last change, for controls that change many times a second.</summary>
    private void ScheduleSave()
    {
        if (_saveTimer is null)
        {
            _saveTimer = DispatcherQueue.CreateTimer();
            _saveTimer.IsRepeating = false;
            _saveTimer.Interval = TimeSpan.FromMilliseconds(800);
            _saveTimer.Tick += (_, _) => _settings.Save();
        }
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    /// <summary>
    /// Runs an action once, a little after <paramref name="ms"/>, counted from the last call: for
    /// a change shown before the speaker reports it, when that report never comes.
    /// </summary>
    private void Restart(ref Microsoft.UI.Dispatching.DispatcherQueueTimer? timer, int ms, Action action)
    {
        if (timer is null)
        {
            timer = DispatcherQueue.CreateTimer();
            timer.IsRepeating = false;
            timer.Interval = TimeSpan.FromMilliseconds(ms + 100);
            timer.Tick += (_, _) =>
            {
                if (!_exiting) action();
            };
        }
        timer.Stop();
        timer.Start();
    }

    /// <summary>Writes a change still waiting in <see cref="ScheduleSave"/> now (on exit).</summary>
    private void FlushSave()
    {
        if (_saveTimer is not { IsRunning: true }) return;
        _saveTimer.Stop();
        _settings.Save();
    }

    private void ShowOnKnobSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        SetHideAfterEnabled(ShowOnKnobSwitch.IsOn);
        if (_loadingSettings) return;
        _settings.ShowOnKnobTurn = ShowOnKnobSwitch.IsOn;
        SaveSettings($"auto-open panel = {_settings.ShowOnKnobTurn}");
    }

    // Disabled cards say why, as Microsoft's settings guidelines ask.
    private void SetHideAfterEnabled(bool enabled)
    {
        HideAfterCard.IsEnabled = enabled;
        HideAfterCard.Description = enabled ? null! : Strings.CloseAfterDisabled;
    }

    /// <summary>The descriptions name the level while the switch is on.</summary>
    private void SetLimitEnabled(bool enabled)
    {
        LimitCard.IsEnabled = enabled;
        LimitCard.Description = enabled ? null! : Strings.HighestLevelDisabled;
        LimitExpander.Description = enabled
            ? Strings.VolumeLimitDescOn(_settings.VolumeLimit, VolumeMax)
            : Strings.VolumeLimitDescOff;
    }

    private void SetStartEnabled(bool enabled)
    {
        StartCard.IsEnabled = enabled;
        StartCard.Description = enabled ? null! : Strings.LevelDisabled;
        StartExpander.Description = enabled
            ? Strings.StartVolumeDescOn(_settings.StartVolume, VolumeMax)
            : Strings.StartVolumeDescOff;
    }

    private void HideAfter_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var index = HideAfterChoice.SelectedIndex;
        if (_loadingSettings || index < 0 || index >= AppSettings.HideChoices.Length
            || AppSettings.HideChoices[index] == _settings.HideAfterSeconds) return; // also raised when the expander first opens
        _settings.HideAfterSeconds = AppSettings.HideChoices[index];
        SaveSettings($"auto-opened panel closes after {_settings.HideAfterSeconds} s");
    }

    private void LimitSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        if (!_loadingSettings) _settings.VolumeLimitEnabled = LimitSwitch.IsOn;
        SetLimitEnabled(LimitSwitch.IsOn);
        if (_loadingSettings) return;
        SaveSettings($"volume limit {(_settings.VolumeLimitEnabled ? $"on, {_settings.VolumeLimit}" : "off")}");
    }

    /// <summary>The speaker's top level (30 on the MR4.5), or 30 before it has said.</summary>
    private int VolumeMax => _speaker.Volume?.Max ?? EdifierProtocol.DefaultMaxVolume;

    private void LimitSlider_ValueChanged(object sender, RangeBaseValueChangedEventArgs e)
    {
        // Also raised while the panel is being built (Minimum 1 moves the value off 0), before
        // the label below exists: that crashed the app when the panel first opened. Handlers that
        // send to the speaker check _built for the same reason.
        if (LimitValue is null) return;
        var level = (int)Math.Clamp(Math.Round(e.NewValue), 1, 30);
        LimitValue.Text = Strings.LevelOfMax(level, VolumeMax);
        if (_loadingSettings || level == _settings.VolumeLimit) return;
        _settings.VolumeLimit = level;
        SetLimitEnabled(_settings.VolumeLimitEnabled);
        SaveSettings($"volume limit {_settings.VolumeLimit}");
    }

    private void StartSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        if (!_loadingSettings) _settings.StartVolumeEnabled = StartSwitch.IsOn;
        SetStartEnabled(StartSwitch.IsOn);
        if (_loadingSettings) return;
        SaveSettings($"start volume {(_settings.StartVolumeEnabled ? $"on, {_settings.StartVolume}" : "off")}");
    }

    private void StartSlider_ValueChanged(object sender, RangeBaseValueChangedEventArgs e)
    {
        if (StartValue is null) return; // still being built (see LimitSlider_ValueChanged)
        var level = (int)Math.Clamp(Math.Round(e.NewValue), 0, 30);
        StartValue.Text = Strings.LevelOfMax(level, VolumeMax);
        if (_loadingSettings || level == _settings.StartVolume) return;
        _settings.StartVolume = level;
        SetStartEnabled(_settings.StartVolumeEnabled);
        SaveSettings($"start volume {_settings.StartVolume}");
    }

    /// <summary>Which shortcuts another app holds, from the app; null when none.</summary>
    private string? _hotkeysTaken;

    internal void ShowHotkeysTaken(string? taken)
    {
        _hotkeysTaken = taken;
        SetHotkeysEnabled(_settings.HotkeysEnabled);
    }

    /// <summary>The description names the keys, or the ones another app already uses.</summary>
    private void SetHotkeysEnabled(bool enabled)
    {
        HotkeyKeysCard.IsEnabled = enabled;
        HotkeyKeysCard.Description = enabled ? null! : Strings.HoldKeysDisabled;
        var keys = _settings.HotkeyModifiers;
        HotkeysExpander.Description = !enabled
            ? Strings.HotkeysDescOff
            : _hotkeysTaken is { } taken
                ? Strings.HotkeysDescTaken(taken)
                : Strings.HotkeysDescOn(keys);
    }

    private void HotkeysSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        if (!_loadingSettings) _settings.HotkeysEnabled = HotkeysSwitch.IsOn;
        SetHotkeysEnabled(HotkeysSwitch.IsOn);
        if (_loadingSettings) return;
        SaveSettings($"keyboard shortcuts {(_settings.HotkeysEnabled ? $"on, {_settings.HotkeyModifiers}" : "off")}");
    }

    private void HotkeyKeysBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var index = HotkeyKeysBox.SelectedIndex;
        if (_loadingSettings || index < 0 || index >= Hotkeys.ModifierChoices.Length
            || Hotkeys.ModifierChoices[index] == _settings.HotkeyModifiers) return;
        _settings.HotkeyModifiers = Hotkeys.ModifierChoices[index];
        _hotkeysTaken = null; // until the new keys are registered
        SetHotkeysEnabled(_settings.HotkeysEnabled);
        SaveSettings($"keyboard shortcuts {_settings.HotkeyModifiers}");
    }

    private void SleepOffSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        if (_loadingSettings) return;
        _settings.PowerOffOnSleep = SleepOffSwitch.IsOn;
        SaveSettings($"turn off when the PC sleeps = {_settings.PowerOffOnSleep}");
    }

    private bool _updatingPowerSaving;
    private bool _updatingDevice;
    private string? _lastSyncedDeviceName;
    private bool _renaming;
    /// <summary>How the last rename went, shown instead of the description; null when there is nothing to say.</summary>
    private Func<string>? _renameResult;

    /// <summary>
    /// The Speaker section: each card shows only when the connected speaker reports the feature
    /// itself (0xD8) and has said what it is set to. Without a reply there is no card, and
    /// without a card no section header.
    /// </summary>
    private void UpdateDeviceSettings(bool connected)
    {
        var caps = connected ? _speaker.Capabilities : null;

        // Audio channel (0xBB/0xBC, Group 4: 1=RightMain, 2=LeftMain)
        var ch = connected ? _speaker.AudioChannel : null;
        var chSupported = caps is { SupportsAudioChannel: true } && ch is { Group: 4, Channel: 1 or 2 };
        ShowCard(ChannelCard, chSupported);
        ChannelCard.Description = Strings.ChannelDesc;

        // HD Audio Codec / LDAC (0x91/0x92: 0=Off, 1=48kHz, 2=96kHz)
        var ldac = connected ? _speaker.HdAudioCodec : null;
        var ldacSupported = caps is { SupportsHdAudioCodec: true } && ldac is { Mode: <= 2 };
        ShowCard(LdacCard, ldacSupported);
        LdacCard.Description = Strings.LdacDesc;

        // Prompt tone (0x86/0x87)
        var tone = connected ? _speaker.PromptTone : null;
        var toneSupported = caps is { SupportsPromptTone: true } && tone is not null;
        ShowCard(PromptToneCard, toneSupported);
        PromptToneCard.Description = Strings.PromptToneDesc;

        // Bluetooth name rename (0xC9/0xCA)
        var nameSupported = caps is { SupportsBtNameSet: true } && _speaker.DeviceName is not null;
        ShowCard(RenameCard, nameSupported);
        if (!connected)
        {
            _lastSyncedDeviceName = null;
            _renameResult = null;
        }
        RenameCard.Description = _renameResult?.Invoke() ?? Strings.RenameDesc;
        ShowCard(SectionSpeakerText, chSupported || ldacSupported || toneSupported || nameSupported);

        _updatingDevice = true;
        try
        {
            if (chSupported && ch is not null)
            {
                var idx = ch.Channel == 2 ? 1 : 0;
                if (ChannelBox.SelectedIndex != idx) ChannelBox.SelectedIndex = idx;
            }
            if (ldacSupported && ldac is not null)
            {
                var idx = (int)ldac.Mode;
                if (LdacBox.SelectedIndex != idx) LdacBox.SelectedIndex = idx;
            }
            if (toneSupported && tone is not null)
            {
                if (PromptToneSwitch.IsOn != tone.Enabled) PromptToneSwitch.IsOn = tone.Enabled;
            }
            if (nameSupported && _speaker.DeviceName is { } devName && devName != _lastSyncedDeviceName)
            {
                _lastSyncedDeviceName = devName;
                if (RenameBox.FocusState == FocusState.Unfocused) RenameBox.Text = devName;
            }
        }
        finally
        {
            _updatingDevice = false;
        }
    }

    private static void ShowCard(FrameworkElement card, bool show)
    {
        var visibility = show ? Visibility.Visible : Visibility.Collapsed;
        if (card.Visibility != visibility) card.Visibility = visibility;
    }

    private void ChannelBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_built || _updatingDevice || ChannelBox.SelectedIndex < 0) return;
        byte channel = ChannelBox.SelectedIndex == 1 ? (byte)2 : (byte)1;
        if (_speaker.RequestAudioChannel(channel))
            Log.Write($"Audio channel -> {(channel == 2 ? "Left main" : "Right main")}");
    }

    private void LdacBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_built || _updatingDevice || LdacBox.SelectedIndex < 0 || LdacBox.SelectedIndex > 2) return;
        var mode = (byte)LdacBox.SelectedIndex;
        if (_speaker.RequestHdAudioCodec(mode))
            Log.Write($"HD audio codec (LDAC) -> {mode}");
    }

    private void PromptToneSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        if (!_built || _updatingDevice) return;
        if (_speaker.RequestPromptTone(PromptToneSwitch.IsOn))
            Log.Write($"Prompt tone -> {(PromptToneSwitch.IsOn ? "on" : "off")}");
    }

    private async void RenameButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_built || _renaming) return;
        var text = (RenameBox.Text ?? "").Trim();
        var byteCount = System.Text.Encoding.UTF8.GetByteCount(text);
        if (text.Length == 0 || byteCount > EdifierProtocol.MaxModelNameBytes)
        {
            ShowRenameResult(() => Strings.RenameTooLong);
            return;
        }
        // "Saved" only once the speaker has said so: no answer within 1.5 s is a failure.
        // The button stays on, so the keyboard focus doesn't move to the switch below it; a second
        // press meanwhile does nothing.
        ShowRenameResult(null);
        _renaming = true;
        Log.Write($"Bluetooth name -> {text}");
        bool saved;
        try
        {
            saved = await _speaker.SetModelNameAsync(text);
        }
        finally
        {
            _renaming = false;
        }
        if (_exiting) return;
        Log.Write(saved ? "Bluetooth name saved." : "Bluetooth name not saved: the speaker didn't confirm it.");
        ShowRenameResult(saved ? () => Strings.RenameSaved : () => Strings.RenameFailed);
    }

    private void ShowRenameResult(Func<string>? result)
    {
        _renameResult = result;
        RenameCard.Description = result?.Invoke() ?? Strings.RenameDesc;
    }

    /// <summary>
    /// The panel closed: the box shows the speaker's name again, not one that was typed and never
    /// saved. A rename still under way keeps its text and its result.
    /// </summary>
    private void ForgetRename()
    {
        if (_renaming) return;
        RenameBox.Text = _speaker.DeviceName ?? "";
        ShowRenameResult(null);
    }

    /// <summary>
    /// Shows the speaker's power saving setting; disabled (and says why) until it is known, and
    /// no card at all once the connected speaker has reported that it has no such setting (MR5BT).
    /// </summary>
    private void UpdatePowerSaving(bool? on)
    {
        var connected = _speaker.State == SpeakerState.Connected;
        ShowCard(PowerSavingCard, !(connected && _speaker.Capabilities is { SupportsEnergySaving: false }));
        PowerSavingCard.IsEnabled = on is not null;
        PowerSavingCard.Description = on is not null ? Strings.PowerSavingDesc
            : !connected ? Strings.NotConnectedYet
            : Strings.PowerSavingUnknown;
        if (on is not { } value || PowerSavingSwitch.IsOn == value) return;
        _updatingPowerSaving = true;
        try
        {
            PowerSavingSwitch.IsOn = value;
        }
        finally
        {
            _updatingPowerSaving = false;
        }
    }

    private void PowerSavingSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        if (!_built || _updatingPowerSaving) return;
        if (_speaker.RequestPowerSaving(PowerSavingSwitch.IsOn))
            Log.Write($"Power saving -> {(PowerSavingSwitch.IsOn ? "on" : "off")}");
    }

    /// <summary>Connect to speaker and Start with Windows, as the app has them.</summary>
    private void UpdateSwitches(bool running, Autostart.State autostart)
    {
        _updatingSwitches = true;
        try
        {
            if (ConnectSwitch.IsOn != running) ConnectSwitch.IsOn = running;
            var starts = autostart == Autostart.State.On;
            if (AutostartSwitch.IsOn != starts) AutostartSwitch.IsOn = starts;
            // Turned off in Windows: only Windows turns it on again, so say where.
            var blocked = autostart == Autostart.State.TurnedOffInWindows;
            AutostartCard.IsEnabled = !blocked;
            AutostartCard.Description = blocked ? Strings.AutostartBlocked : null!;
        }
        finally
        {
            _updatingSwitches = false;
        }
    }

    private void ConnectSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        if (!_updatingSwitches) _ = _commands.SetConnected(ConnectSwitch.IsOn);
    }

    private void AutostartSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        if (!_updatingSwitches) _commands.SetAutostart(AutostartSwitch.IsOn);
    }

    private void ExitButton_Click(object sender, RoutedEventArgs e) => _commands.Exit();

    /// <summary>What an MCP app runs: this exe with --mcp.</summary>
    private static string McpCommand => $"\"{Environment.ProcessPath}\" --mcp";

    private void SetMcpEnabled(bool enabled)
    {
        McpCommandCard.IsEnabled = enabled;
        McpCommandCard.Description = enabled ? Strings.McpCmdDescOn : Strings.McpCmdDescOff;
        McpExpander.Description = enabled ? Strings.McpDescOn : Strings.McpDescOff;
    }

    private void McpSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        SetMcpEnabled(McpSwitch.IsOn);
        if (_loadingSettings) return;
        _settings.McpEnabled = McpSwitch.IsOn;
        SaveSettings($"AI assistants (MCP) = {_settings.McpEnabled}");
    }

    private void McpCopyButton_Click(object sender, RoutedEventArgs e)
    {
        var package = new Windows.ApplicationModel.DataTransfer.DataPackage();
        package.SetText(McpCommand);
        Windows.ApplicationModel.DataTransfer.Clipboard.SetContent(package);
        McpCopyButton.Content = Strings.Copied;
    }
}
