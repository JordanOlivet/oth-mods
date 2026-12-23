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
        Assert.Equal("F3 Rechercher|Échap Fermer", Shown(pad: false, Make.French));

        state.Apply(PanelAction.Down);
        Assert.Equal("A Settings|B Close", Shown(pad: true, Make.English));

        state.Apply(PanelAction.Accept);
        Assert.Equal("D-pad Change|L3 Favorite|LB+RB Other mod|B Back", Shown(pad: true, Make.English));

        // A text does not move with left and right.
        state.Apply(PanelAction.Down);
        Assert.Equal("Entrée Saisir|Inser Favori|Pg préc.+Pg suiv. Mod|Échap Retour", Shown(pad: false, Make.French));
        Assert.Equal("L3 Favorite|LB+RB Other mod|B Back", Shown(pad: true, Make.English));
    }

    [Fact]
    public void OffersTheResetsWhenTheyWouldChangeSomething()
    {
        state.Open([Make.Page("B", new FakeEntry("X/On", true))], Make.English);
        state.Apply(PanelAction.Accept);
        state.Apply(PanelAction.Left);
        Assert.Equal("D-pad Change|X Default|Y Undo|L3 Favorite|LB+RB Other mod|B Back", Shown(pad: true, Make.English));

        state.Apply(PanelAction.Back);
        Assert.Equal("Enter Settings|Del Reset the mod|F3 Search|Esc Close", Shown(pad: false, Make.English));
        state.Apply(PanelAction.Reset);
        Assert.Equal("Enter Confirm|Esc Cancel", Shown(pad: false, Make.English));
    }
}
