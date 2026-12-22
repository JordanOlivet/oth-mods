namespace OTH.Settings;

/// <summary>
/// What a mod tells a settings menu of one of its entries, attached as a tag of its <c>ConfigDescription</c> (ADR-020).
/// OTH.ModSettings reads it by the names of this type and its fields: this file can be copied into any mod, which then
/// needs no reference to the menu and runs the same without it.
/// </summary>
internal sealed class ModSettingTag
{
    // Each mod sets the fields it needs.
#pragma warning disable CS0649
    /// <summary>The setting's name on screen, instead of its key.</summary>
    public string? Name;
    public string? NameFr;
    public string? DescriptionFr;

    /// <summary>The French title of the entry's section, on any entry of it.</summary>
    public string? SectionFr;

    /// <summary>For a text: <c>key</c>, <c>keys</c> (a key that may hold modifiers) or <c>button</c>.</summary>
    public string? Kind;

    /// <summary>For a key or a button, where it does something: <c>driving</c>, <c>map</c>, <c>garage</c> (the mechanic menu), <c>menus</c>, <c>photo</c>. Null: everywhere.</summary>
    public string[]? Where;

    /// <summary>The mod understands an empty text as "no key".</summary>
    public bool CanBeEmpty;
    public bool Advanced;
    public bool Hidden;

    /// <summary>The setting applies at the next start of the game.</summary>
    public bool Restart;
    public string[]? Choices;
    public string[]? ChoicesFr;

    // NaN is "not said".
    public double Min = double.NaN;
    public double Max = double.NaN;
    public double Step = double.NaN;
#pragma warning restore CS0649
}
