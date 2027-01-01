using System;

namespace OTH.GarageStatistics.Core;

/// <summary>The card's words, in French when the game is in French, else in English; the cars' names are the game's.</summary>
internal sealed class CardTexts
{
    public static readonly CardTexts English = new(false);
    public static readonly CardTexts French = new(true);

    private readonly bool french;

    private CardTexts(bool french)
    {
        this.french = french;
    }

    /// <summary>The words for a game locale's code ("fr", "en-US"); English for any language but French.</summary>
    public static CardTexts ForLocale(string? code) =>
        code is not null && code.StartsWith("fr", StringComparison.OrdinalIgnoreCase) ? French : English;

    public char DecimalSeparator => french ? ',' : '.';

    public string PerformanceTab => Pick("PERFORMANCE", "PERFORMANCES");

    public string DrivingTab => Pick("DRIVING", "CONDUITE");

    public string TopSpeed => Pick("Top Speed", "Vitesse max");

    public string Acceleration => Pick("Acceleration", "Accélération");

    public string Climbing => Pick("Climbing", "Montée");

    public string Handling => Pick("Handling", "Tenue de route");

    public string Offroad => Pick("Off-road", "Tout-terrain");

    public string Power => Pick("Power", "Puissance");

    public string Torque => Pick("Torque", "Couple");

    public string Weight => Pick("Weight", "Poids");

    public string Drivetrain => Pick("Drivetrain", "Transmission");

    public string Gears => Pick("Gears", "Rapports");

    public string Tires => Pick("Tires", "Pneus");

    public string SkidPlates => Pick("Skid plates", "Plaques de protection");

    public string WaterResistant => Pick("Water resistant", "Résistant à l'eau");

    public string EffectUnknown => Pick("effect unknown", "effet inconnu");

    /// <summary>Goes after the name of a car shown without its parts.</summary>
    public string StockSuffix => Pick(" (stock)", " (d'origine)");

    public string PinnedForComparison => Pick("Pinned for comparison", "Épinglée pour comparer");

    public string TipHeading => Pick("TIP-OVER ANGLES (STATIC)", "ANGLES DE RENVERSEMENT (À L'ARRÊT)");

    public string TipSide => Pick("Side", "Sur le côté");

    public string TipUphill => Pick("Uphill", "En montée");

    public string TipDownhill => Pick("Downhill", "En descente");

    public string GearHeading => Pick("MAX SPEED PER GEAR", "VITESSE MAX PAR RAPPORT");

    public string GroundClearance => Pick("Ground clearance", "Garde au sol");

    public string CenterDifferential => Pick("Center diff", "Diff. central");

    public string InterAxleDifferential => Pick("Inter-axle diff", "Diff. inter-ponts");

    public string TurningRadius => Pick("Turning radius", "Rayon de braquage");

    public string Winch => Pick("Winch", "Treuil");

    public string Front => Pick("FRONT →", "AVANT →");

    public string CenterOfGravity => Pick("Center of gravity", "Centre de gravité");

    public string DifferentialOpen => Pick("Open", "Libre");

    public string DifferentialLocked => Pick("Locked", "Bloqué");

    public string DifferentialLimitedSlip => Pick("Limited-slip", "Autobloquant");

    /// <summary>Goes after a metric horsepower.</summary>
    public string MetricHorsepower => Pick(" PS", " ch");

    public string Hold => Pick("hold", "maintenir");

    public string SwitchTab => Pick("Switch tab", "Onglet");

    /// <summary>The compare key's hint, which says what a press does now: over the car list it pins the car shown, which then has no comparison.</summary>
    public string CompareHint(CompareStep step) => step switch
    {
        CompareStep.Pin => Pick("Pin car", "Épingler"),
        CompareStep.Stop => StopComparing,
        _ => Pick("Compare", "Comparer"),
    };

    public string StopComparing => Pick("Stop comparing", "Ne plus comparer");

    public string CenterOfGravityMarker => Pick("CoG marker", "Centre de gravité");

    /// <summary>"4x4 part-time", or its short form "4x4 PT" while comparing.</summary>
    public string PartTime(bool shortForm) => shortForm ? Pick("4x4 PT", "4x4 encl.") : Pick("4x4 part-time", "4x4 enclenchable");

    /// <summary>"4x4 full-time", or its short form "4x4 FT" while comparing.</summary>
    public string FullTime(bool shortForm) => shortForm ? Pick("4x4 FT", "4x4 perm.") : Pick("4x4 full-time", "4x4 permanent");

    /// <summary>Goes after the drivetrain of a car with a low range.</summary>
    public string LowRange(bool shortForm) => shortForm ? Pick(" + low", " + courte") : Pick(" + low range", " + gamme courte");

    /// <summary>"F 52% / R 48%".</summary>
    public string WeightSplit(string front, string rear) => Pick($"F {front}% / R {rear}%", $"AV {front} % / AR {rear} %");

    /// <summary>The torque the damage takes; <paramref name="percent"/> carries its minus sign.</summary>
    public string Damage(string percent) => Pick($"Damage: {percent}% torque", $"Dégâts : {percent} % de couple");

    private string Pick(string englishText, string frenchText) => french ? frenchText : englishText;
}
