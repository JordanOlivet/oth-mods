using System.Linq;
using OTH.GarageStatistics.Core;
using Xunit;

namespace OTH.GarageStatistics.Tests;

/// <summary>The card in a French game: its words, its decimal comma and its units.</summary>
public class CardTextsTests
{
    private static readonly DisplayFormat French = new(Units.Metric, CardTexts.French);

    private static readonly string[] OnThePerformanceTab =
    [
        "PERFORMANCES", "CONDUITE", "Tenue de route", "Puissance", "178 ch", "Plaques de protection", "Résistant à l'eau", "maintenir",
    ];

    private static readonly string[] OnTheDrivingTab =
    [
        "AVANT →", "ANGLES DE RENVERSEMENT (À L'ARRÊT)", "En montée", "VITESSE MAX PAR RAPPORT (km/h)", "Garde au sol", "Diff. central",
        "Rayon de braquage", "Treuil",
    ];

    [Theory]
    [InlineData("fr", true)]
    [InlineData("fr-FR", true)]
    [InlineData("FR", true)]
    [InlineData("en", false)]
    [InlineData("de", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void SpeaksFrenchInAFrenchGameAndEnglishInAnyOther(string? code, bool french) =>
        Assert.Same(french ? CardTexts.French : CardTexts.English, CardTexts.ForLocale(code));

    [Fact]
    public void WritesNumbersTheFrenchWay()
    {
        Assert.Equal("136 ch", French.Power(100));
        Assert.Equal("5,1 m", French.TurningRadius(5.130127));
        Assert.Equal("−0,5", French.Number(-0.5, 1));
        Assert.Equal("31,5″ (80 cm)", French.Tires(0.8));
        Assert.Equal("30″ (76 cm)", French.Tires(0.762));
        Assert.Equal("AV 53 % / AR 47 %", French.WeightSplit(52.5));
        Assert.Equal("Dégâts : −25 % de couple", CarDamage.Line(25, CardTexts.French));
        Assert.Equal("Centre de gravité · 52 cm", CogMarkerLayout.TagText(CardTexts.French, "52 cm", null));
    }

    [Fact]
    public void NamesTheDrivetrainInFrench()
    {
        Assert.Equal("4x4 enclenchable + gamme courte", French.Drivetrain(DriveKind.FourWheelPartTime, true, false));
        Assert.Equal("4x4 perm. + courte", French.Drivetrain(DriveKind.FourWheelFullTime, true, true));
        Assert.Equal("Autobloquant", French.Differential(DifferentialKind.LimitedSlip));
    }

    [Theory]
    [InlineData(CompareStep.Pin, "Pin car", "Épingler")]
    [InlineData(CompareStep.Resume, "Compare", "Comparer")]
    [InlineData(CompareStep.Stop, "Stop comparing", "Ne plus comparer")]
    internal void SaysWhatAPressOfTheCompareKeyDoes(CompareStep step, string english, string french) =>
        Assert.Equal((english, french), (CardTexts.English.CompareHint(step), CardTexts.French.CompareHint(step)));

    [Fact]
    public void LabelsTheWholeCardInFrench()
    {
        CardModel model = CardModels.Of(CardTestCars.Car, new StatScale(), French, "Test", null, false, null, false) with
        {
            WaterResistant = true,
            Hints = [new FooterHint("CogMarker", new KeyCap("R3"), CardTexts.French.CenterOfGravityMarker, Held: true)],
        };

        string[] performance = Texts(model);
        string[] driving = Texts(model with { Tab = CardTab.Driving });

        Assert.All(OnThePerformanceTab, text => Assert.Contains(text, performance));
        Assert.All(OnTheDrivingTab, text => Assert.Contains(text, driving));
    }

    private static string[] Texts(CardModel model) =>
        [.. CardLayout.Build(model, CardMetrics.For(20), new Rgba(1, 1, 1), (text, _) => 10 * text.Length).Elements.OfType<CardText>().Select(text => text.Text)];
}
