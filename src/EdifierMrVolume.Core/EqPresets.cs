namespace EdifierMrVolume.Core;

/// <summary>An equalizer preset: steps from flat by band frequency (Hz); other bands stay flat.</summary>
public sealed record EqPreset(string Name, IReadOnlyDictionary<int, int> StepsByFrequency)
{
    /// <summary>The preset as steps for each band of this speaker's curve.</summary>
    public int[] StepsFor(EdifierProtocol.EqCurve curve) =>
        curve.Bands.Select(b => StepsByFrequency.TryGetValue(b.Frequency, out var s) ? s : 0).ToArray();
}

/// <summary>
/// Presets chosen by listening on an MR4.5. They are based on the MR4.5's measurements: -3 dB at
/// 60 Hz and an upper-bass hump at 120-150 Hz (Erin's Audio Corner), a mid-bass hump around
/// 125 Hz and a dip at 2-3 kHz (ecoustics).
/// </summary>
public static class EqPresets
{
    /// <summary>The user's own curve, as saved in settings.json (kept for existing settings).</summary>
    public const string CustomName = "Custom";

    /// <summary>
    /// How the list shows the user's own curve. "Custom" is the name of the speakers' sound mode,
    /// so the curve gets a name of its own.
    /// </summary>
    public const string CustomLabel = "Your curve";

    /// <summary>What the list shows for a saved choice.</summary>
    public static string Label(string choice) => choice == CustomName ? CustomLabel : choice;

    /// <summary>The saved choice for what the list shows.</summary>
    public static string ChoiceFor(string label) => label == CustomLabel ? CustomName : label;

    public static readonly IReadOnlyList<EqPreset> All = new EqPreset[]
    {
        // More low bass, a little less of the hump.
        new("Deep bass", new Dictionary<int, int> { [62] = 3, [125] = -1 }),
        // Evens out the hump and the dip around the 2.8 kHz crossover.
        new("Balanced", new Dictionary<int, int> { [125] = -2, [2000] = 2 }),
        new("Deep + balanced", new Dictionary<int, int> { [62] = 3, [125] = -2, [2000] = 2 }),
    };

    public static EqPreset? Find(string? name) => All.FirstOrDefault(p => p.Name == name);

    /// <summary>The preset this curve is exactly, or null.</summary>
    public static EqPreset? Match(EdifierProtocol.EqCurve curve) =>
        All.FirstOrDefault(p => p.StepsFor(curve).SequenceEqual(curve.Steps));

    /// <summary>
    /// What the equalizer shows for the speaker's curve, and the user's Custom curve to keep.
    /// The speaker has one custom curve, which a preset overwrites, so the app keeps the user's
    /// own: a chosen Custom stays Custom (and follows the speaker); otherwise a curve that is a
    /// preset shows as that preset, and any other curve (the user's own on first use, or one set
    /// in the phone app) becomes Custom and is kept.
    /// </summary>
    public static (string Choice, int[]? Custom) Resolve(string? savedChoice, int[]? savedCustom,
        EdifierProtocol.EqCurve curve)
    {
        var choice = savedChoice == CustomName ? CustomName : Match(curve)?.Name ?? CustomName;
        return (choice, choice == CustomName ? curve.Steps : savedCustom);
    }

    /// <summary>
    /// The curves a change goes through, to keep until the speaker has one of them: what it had,
    /// and what was asked for since. Null when there is nothing to change.
    /// </summary>
    public static int[][]? Started(int[][]? unfinished, int[] from, int[] to)
    {
        if (unfinished is null) return from.SequenceEqual(to) ? null : [from, to];
        return unfinished.Any(c => c.SequenceEqual(to)) ? unfinished : [.. unfinished, to];
    }

    /// <summary>
    /// True when the speaker's curve is a change that stopped halfway: the bands are written one
    /// by one, so after a lost link or reply each band is from one of these curves, but together
    /// they are none of them. Such a mix is nobody's choice, so it must never be saved as the
    /// user's own curve. A curve that is none of this was set elsewhere.
    /// </summary>
    public static bool StoppedHalfway(int[][]? unfinished, int[] steps) =>
        unfinished is not null
        && unfinished.All(c => c.Length == steps.Length)
        && !unfinished.Any(c => c.SequenceEqual(steps))
        && Enumerable.Range(0, steps.Length).All(i => unfinished.Any(c => c[i] == steps[i]));
}
