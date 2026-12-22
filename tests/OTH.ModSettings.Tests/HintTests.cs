using System.Linq;
using OTH.ModSettings.Core;
using Xunit;

namespace OTH.ModSettings.Tests;

public class HintTests
{
    private readonly PanelState state = new();

    private string Shown(bool pad, Texts texts) => string.Join(
        '|', Hints.For(state, pad, texts).Select(hint => string.Join('+', hint.Caps.Select(cap => cap.Text)) + " " + hint.Label));

    [Fact]
    public void OffersWhatTheListAndTheDeviceAllow()
    {
        state.Open([Make.Page("A"), Make.Page("B", new FakeEntry("X/On", true), new FakeEntry("X/Text", ""))], Make.French);
        Assert.Equal("Échap Fermer", Shown(pad: false, Make.French));

        state.Apply(PanelAction.Down);
        Assert.Equal("A Settings|B Close", Shown(pad: true, Make.English));

        state.Apply(PanelAction.Accept);
        Assert.Equal("D-pad Change|LB+RB Other mod|B Back", Shown(pad: true, Make.English));

        // A text does not move with left and right.
        state.Apply(PanelAction.Down);
        Assert.Equal("Pg préc.+Pg suiv. Autre mod|Échap Retour", Shown(pad: false, Make.French));
    }
}
