using System.Collections.Generic;

namespace OTH.ModSettings.Core;

/// <summary>
/// What is said of a setting beyond its declaration, by its mod's tag (ADR-020) or by the completing file (ADR-021).
/// Null is "not said".
/// </summary>
internal sealed record SettingFacts
{
    public static readonly SettingFacts None = new();

    public string? Name { get; init; }

    public string? NameFr { get; init; }

    public string? DescriptionFr { get; init; }

    public string? SectionFr { get; init; }

    /// <summary><c>key</c>, <c>keys</c> (a key that may hold modifiers) or <c>button</c>.</summary>
    public string? Kind { get; init; }

    /// <summary>For a key, where it does something: <c>driving</c>, <c>map</c>, <c>garage</c>, <c>menus</c>, <c>photo</c>; not said is everywhere.</summary>
    public IReadOnlyList<string>? Where { get; init; }

    public bool? CanBeEmpty { get; init; }

    public bool? Advanced { get; init; }

    public bool? Hidden { get; init; }

    public bool? Restart { get; init; }

    public IReadOnlyList<string>? Choices { get; init; }

    public IReadOnlyList<string>? ChoicesFr { get; init; }

    public double? Min { get; init; }

    public double? Max { get; init; }

    public double? Step { get; init; }

    /// <summary>These facts, completed by others where they say nothing.</summary>
    public SettingFacts CompletedBy(SettingFacts other) => new()
    {
        Name = Name ?? other.Name,
        // A name's translation goes with it: the completing file's would translate another name.
        NameFr = NameFr ?? (Name is null ? other.NameFr : null),
        DescriptionFr = DescriptionFr ?? other.DescriptionFr,
        SectionFr = SectionFr ?? other.SectionFr,
        Kind = Kind ?? other.Kind,
        Where = Where ?? other.Where,
        CanBeEmpty = CanBeEmpty ?? other.CanBeEmpty,
        Advanced = Advanced ?? other.Advanced,
        Hidden = Hidden ?? other.Hidden,
        Restart = Restart ?? other.Restart,
        Choices = Choices ?? other.Choices,
        ChoicesFr = ChoicesFr ?? (Choices is null ? other.ChoicesFr : null),
        Min = Min ?? other.Min,
        Max = Max ?? other.Max,
        Step = Step ?? other.Step,
    };
}
