namespace EdifierMrVolume.Core.Tests;

/// <summary>Telling a change that stopped halfway from a curve somebody chose.</summary>
public class EqPresetsTests
{
    private static readonly int[] Own = [3, -1, 0, 2, 0, 0, 0, 0, 0];
    private static readonly int[] Deep = [3, -2, 0, 0, 0, 2, 0, 0, 0];
    private static readonly int[] Flat = new int[9];

    [Fact]
    public void A_mix_of_old_and_new_bands_stopped_halfway() =>
        Assert.True(EqPresets.StoppedHalfway([Own, Flat], [0, 0, 0, 2, 0, 0, 0, 0, 0]));

    [Fact]
    public void So_did_a_mix_of_several_changes_in_a_row() =>
        Assert.True(EqPresets.StoppedHalfway([Own, Deep, Flat], [0, -2, 0, 2, 0, 0, 0, 0, 0]));

    [Fact]
    public void The_curve_asked_for_or_the_old_one_is_whole()
    {
        Assert.False(EqPresets.StoppedHalfway([Own, Flat], Flat));
        Assert.False(EqPresets.StoppedHalfway([Own, Flat], Own));
    }

    [Fact]
    public void A_curve_set_elsewhere_is_not_a_mix() =>
        Assert.False(EqPresets.StoppedHalfway([Own, Flat], [5, 0, 0, 2, 0, 0, 0, 0, 0]));

    [Fact]
    public void Nothing_under_way_and_another_number_of_bands_are_not_a_mix()
    {
        Assert.False(EqPresets.StoppedHalfway(null, Own));
        Assert.False(EqPresets.StoppedHalfway([Own, Flat], [0, 0, 2]));
    }

    [Fact]
    public void Started_keeps_the_first_curve_and_each_one_asked_for()
    {
        Assert.Null(EqPresets.Started(null, Own, Own));
        var once = EqPresets.Started(null, Own, Deep);
        Assert.Equal([Own, Deep], once);
        Assert.Equal([Own, Deep, Flat], EqPresets.Started(once, Deep, Flat));
        Assert.Same(once, EqPresets.Started(once, Deep, Own));
    }

    [Theory]
    [InlineData(EdifierProtocol.CmdSetModelName, "00", true)]
    [InlineData(EdifierProtocol.CmdSetModelName, "01", false)]
    [InlineData(EdifierProtocol.CmdSetEqBand, "02", true)]
    [InlineData(EdifierProtocol.CmdSetPowerSaving, "00", false)] // the previous value
    [InlineData(EdifierProtocol.CmdSetPromptTone, "020100", false)] // an echo
    public void Only_known_acknowledgements_can_say_no(byte command, string reply, bool refusal) =>
        Assert.Equal(refusal, EdifierProtocol.IsRefusal(command, Convert.FromHexString(reply)));
}
