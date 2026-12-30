using Microsoft.Win32;

namespace EdifierMrVolume;

/// <summary>Per-user "start with Windows" via the HKCU Run key.</summary>
internal static class Autostart
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "EdifierMrVolume";

    /// <summary>
    /// Where Windows keeps what the user turned off in Settings › Apps › Startup or Task Manager.
    /// Not documented by Microsoft; an odd first byte means off, and no value means on.
    /// </summary>
    private const string ApprovedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";

    public enum State { Off, On, TurnedOffInWindows }

    /// <summary>Whether this copy starts at sign-in, and if not, whether Windows was told so.</summary>
    public static State Current
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            var registered = key?.GetValue(ValueName) is string command
                && Environment.ProcessPath is { } exe
                && command.Contains(exe, StringComparison.OrdinalIgnoreCase);
            if (!registered) return State.Off;
            using var approved = Registry.CurrentUser.OpenSubKey(ApprovedKey);
            return approved?.GetValue(ValueName) is byte[] { Length: > 0 } flags && (flags[0] & 1) != 0
                ? State.TurnedOffInWindows
                : State.On;
        }
    }

    public static void Set(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (enabled && Environment.ProcessPath is { } exe)
        {
            key.SetValue(ValueName, $"\"{exe}\"");
            Log.Write($"Autostart on: {exe}");
        }
        else
        {
            key.DeleteValue(ValueName, throwOnMissingValue: false);
            Log.Write("Autostart off.");
        }
    }
}
