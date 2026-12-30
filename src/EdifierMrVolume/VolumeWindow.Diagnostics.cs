using System.Diagnostics;
using System.Globalization;
using EdifierMrVolume.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;

namespace EdifierMrVolume;

/// <summary>Diagnostics and About.</summary>
public sealed partial class VolumeWindow
{
    public void UpdateDiagnostics(SpeakerDiagnostics d, string displayModel, string appVersion)
    {
        DiagStatus.Text = d.State switch
        {
            SpeakerState.Connected when d.ConnectedSince is { } since =>
                Strings.DiagConnectedSince(since.ToString("T", CultureInfo.CurrentCulture)),
            SpeakerState.Connected => Strings.DiagConnected,
            SpeakerState.Connecting => Strings.DiagConnecting,
            SpeakerState.Searching => Strings.DiagSearching,
            _ => Strings.DiagReleased,
        };
        DiagExpander.Description = DiagStatus.Text;
        // Mention the name the speaker reports only when it says something the model doesn't.
        DiagSpeaker.Text = d.DeviceName is { } name && d.Model is { } model
                           && !name.Contains(model, StringComparison.OrdinalIgnoreCase)
            ? Strings.DiagReports(displayModel, name)
            : displayModel;
        DiagFirmware.Text = d.Firmware ?? "–";
        DiagAddress.Text = d.Address ?? "–";
        DiagDecoding.Text = Strings.AudioDecodingDisplay(_speaker.State == SpeakerState.Connected ? _speaker.AudioDecoding : null);
        DiagReconnects.Text = d.Reconnects.ToString();
        DiagError.Text = d.LastError ?? Strings.DiagNone;
        AboutExpander.Description = Strings.AboutVersion(appVersion);
    }

    private void DiagExpander_Expanded(object sender, EventArgs e) => _speaker.RefreshAudioDecoding();

    private string? _aboutIcon;

    /// <summary>
    /// The app icon in the About row, with a tiny LED in the colour of the speaker's sound mode
    /// as the settings open (it doesn't follow a change while they are showing); without one
    /// while the mode isn't known. One prepared picture per mode, made by tools/make-icon.ps1.
    /// </summary>
    private void ShowAboutIcon()
    {
        var name = _speaker.SoundMode?.Mode switch
        {
            0 => "app-icon-monitor.svg",
            1 => "app-icon-music.svg",
            2 => "app-icon-custom.svg",
            _ => "app-icon.svg",
        };
        if (name == _aboutIcon) return;
        var path = Path.Combine(AppContext.BaseDirectory, "Assets", name);
        if (!File.Exists(path)) return;
        AboutExpander.HeaderIcon = new ImageIcon { Source = new SvgImageSource(new Uri(path)) };
        _aboutIcon = name;
    }

    /// <summary>
    /// Reconnect (Diagnostics and the connection bar). It stays enabled, so keyboard focus
    /// doesn't drop while it works; a second press meanwhile does nothing.
    /// </summary>
    private async void ReconnectButton_Click(object sender, RoutedEventArgs e)
    {
        if (_reconnecting) return;
        _reconnecting = true;
        try
        {
            await _commands.Reconnect();
        }
        finally
        {
            _reconnecting = false;
        }
    }

    private void OpenLogButton_Click(object sender, RoutedEventArgs e) => Open(Log.FilePath);

    private void GitHubLink_Click(object sender, RoutedEventArgs e) => Open(RepoUrl);

    private void ReportLink_Click(object sender, RoutedEventArgs e) =>
        Open($"{RepoUrl}/issues/new?template=bug_report.yml");

    private static void Open(string target)
    {
        try
        {
            Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Log.Write($"Could not open {target}: {ex.Message}");
        }
    }
}
