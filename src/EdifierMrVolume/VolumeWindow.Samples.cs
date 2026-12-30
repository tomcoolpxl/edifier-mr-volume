using System.Runtime.InteropServices.WindowsRuntime;
using CommunityToolkit.WinUI.Controls;
using EdifierMrVolume.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace EdifierMrVolume;

/// <summary>Pictures of the window for the smoke test (App.RenderSamples), without a speaker.</summary>
public sealed partial class VolumeWindow
{
    /// <summary>
    /// Builds the window, shows a made-up speaker in it, opens every fold and saves both views as
    /// <paramref name="path"/>-main.png and -settings.png. Doesn't take the focus.
    /// </summary>
    internal static async Task RenderSamplesAsync(string path, string appVersion)
    {
        var eq = new EdifierProtocol.EqCurve(12, 1,
            new[] { 62, 125, 250, 500, 1000, 2000, 4000, 8000, 16000 }
                .Select((hz, i) => new EdifierProtocol.EqBand(i, hz, 6 + i % 3 - 1)).ToArray());
        // Choices that fit that curve, so nothing is resolved and saved.
        var settings = new AppSettings { FirstRunDone = true, EqChoice = EqPresets.CustomName, CustomEq = eq.Steps, Language = Strings.CurrentCode };
        await using var speaker = new SpeakerConnection(); // never started
        var window = new VolumeWindow(speaker, settings, new WindowCommands(
            () => Task.CompletedTask, () => Task.CompletedTask, _ => Task.CompletedTask, _ => { }, () => { }, () => { },
            () => null, _ => null));
        try
        {
            window.Peek(60);
            window.Update(SpeakerState.Connected, new VolumeLevel(12, 30), "Edifier MR4.5", null,
                new EdifierProtocol.SoundState(2, [2, 0, 30, 3, 0, 1]), eq, running: true, Autostart.State.On);
            window.UpdateDiagnostics(speaker.GetDiagnostics(), "Edifier MR4.5", appVersion);
            await SaveAsync(window.MainView, $"{path}-main.png");
            window.ShowSettingsView();
            foreach (var fold in FoldsIn(window.SettingsContent)) fold.IsExpanded = true;
            window.LowCutExpander.IsExpanded = true;
            await SaveAsync(window.SettingsContent, $"{path}-settings.png");
        }
        finally
        {
            window.CloseForExit();
        }
    }

    private static IEnumerable<SettingsExpander> FoldsIn(Panel panel) =>
        panel.Children.OfType<SettingsExpander>().Concat(panel.Children.OfType<Panel>().SelectMany(FoldsIn));

    private static async Task SaveAsync(FrameworkElement view, string file)
    {
        await Task.Delay(1000); // laid out, and the folds' animations done
        var picture = new RenderTargetBitmap();
        await picture.RenderAsync(view);
        if (picture.PixelWidth == 0 || picture.PixelHeight == 0) throw new InvalidOperationException($"{view.Name} drew nothing.");
        var pixels = (await picture.GetPixelsAsync()).ToArray();
        // The view itself is see-through: put it on about the colour the acrylic behind it has.
        var back = view.ActualTheme == ElementTheme.Dark ? 0x2C : 0xF3;
        for (var i = 0; i < pixels.Length; i += 4)
        {
            var through = 255 - pixels[i + 3];
            for (var c = 0; c < 3; c++) pixels[i + c] = (byte)Math.Min(255, pixels[i + c] + back * through / 255);
            pixels[i + 3] = 255;
        }
        using var stream = new InMemoryRandomAccessStream();
        var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, stream);
        encoder.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied,
            (uint)picture.PixelWidth, (uint)picture.PixelHeight, 96, 96, pixels);
        await encoder.FlushAsync();
        using var reader = stream.AsStreamForRead();
        await using var target = File.Create(file);
        await reader.CopyToAsync(target);
    }
}
