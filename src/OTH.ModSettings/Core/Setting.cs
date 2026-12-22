using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace OTH.ModSettings.Core;

/// <summary>How the panel shows and changes a setting.</summary>
internal enum SettingKind
{
    Toggle,
    Number,
    Choice,
    Text,
    Key,
    PadButton,
    ReadOnly,
}

/// <summary>A value a setting can take, and its text on screen.</summary>
internal sealed record Choice(object Value, string Label);

/// <summary>
/// One setting as the panel shows it, made each time the panel opens: the entry its mod declared, with what the mod's
/// tag and the completing file add.
/// </summary>
internal sealed class Setting
{
    private static readonly Regex WordStart = new("(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])", RegexOptions.CultureInvariant);

    private readonly IEntry entry;
    private readonly Texts texts;

    // A number may have one bound only: a distance starts at 0, whatever its mod accepts at most.
    private readonly (double Min, double Max) limits;

    public Setting(IEntry entry, SettingFacts completing, Texts texts)
    {
        this.entry = entry;
        this.texts = texts;
        SettingFacts facts = entry.Tag.CompletedBy(completing);
        string english = entry.Tag.Name ?? GivenName(entry) ?? facts.Name ?? Humanize(entry.Key);
        Name = texts.French && facts.NameFr is not null ? facts.NameFr : english;
        Description = texts.French && facts.DescriptionFr is not null ? facts.DescriptionFr : entry.Description;
        SectionFr = facts.SectionFr;
        Hidden = entry.HiddenByMod || facts.Hidden == true;
        Advanced = facts.Advanced == true;
        Restart = facts.Restart == true;
        Choices = ChoicesOf(entry, facts, texts.French);
        Kind = KindOf(entry, facts, Choices);
        CanBeEmpty = facts.CanBeEmpty == true;
        Places = KeyPlaceNames.Parse(facts.Where);
        TakesModifiers = Kind == SettingKind.Key && (facts.Kind == "keys" || HoldsModifier(entry.Value) || HoldsModifier(entry.DefaultValue));
        Before = entry.Value;
        if (Kind == SettingKind.Number)
        {
            (double Min, double Max) said = (facts.Min ?? double.NegativeInfinity, facts.Max ?? double.PositiveInfinity);
            // A tag is another author's: bounds the wrong way round bound nothing.
            limits = entry.Range ?? (said.Min < said.Max ? said : (double.NegativeInfinity, double.PositiveInfinity));
            Range = double.IsFinite(limits.Max - limits.Min) ? limits : null;
            Step = facts.Step ?? NumberSteps.For(IsWhole(entry.ValueType), Range, ToDouble(entry.DefaultValue));
        }
    }

    public string Id => entry.Category + "/" + entry.Key;

    public string Category => entry.Category;

    public string Name { get; }

    public string Description { get; }

    public string? SectionFr { get; }

    public SettingKind Kind { get; }

    public bool Hidden { get; }

    public bool Advanced { get; }

    public bool Restart { get; }

    public bool CanBeEmpty { get; }

    /// <summary>For a key, where it does something.</summary>
    public KeyPlaces Places { get; }

    public bool TakesModifiers { get; }

    public IReadOnlyList<Choice> Choices { get; }

    /// <summary>The bounds of a number that has both, for its bar.</summary>
    public (double Min, double Max)? Range { get; }

    public double Step { get; }

    /// <summary>The value when the panel opened.</summary>
    public object? Before { get; }

    public ISettingsFile File => entry.File;

    public object? Value => entry.Value;

    public bool IsDefault => Equals(entry.Value, entry.DefaultValue);

    /// <summary>Whether resetting its whole mod resets it: the keys have a reset of their own.</summary>
    public bool ResetWithMod => !IsDefault && !IsKey && Kind != SettingKind.ReadOnly;

    public bool IsKey => Kind is SettingKind.Key or SettingKind.PadButton;

    public bool IsChanged => !Equals(entry.Value, Before);

    /// <summary>Whether left and right change it.</summary>
    public bool Moves => Kind is SettingKind.Toggle or SettingKind.Number || (Kind == SettingKind.Choice && Choices.Count > 1);

    /// <summary>The value's place between its bounds, from 0 to 1; null without bounds.</summary>
    public double? Fraction => Range is { } range
        ? Math.Clamp((ToDouble(entry.Value) - range.Min) / (range.Max - range.Min), 0, 1)
        : null;

    public KeyCombination? Keys => Kind == SettingKind.Key ? KeyCombination.Parse(entry.Value?.ToString()) : null;

    public string ValueText => TextOf(entry.Value);

    /// <summary>The value from before the panel opened.</summary>
    public string BeforeText => TextOf(Before);

    /// <summary>What typing starts from.</summary>
    public string EditText => Kind == SettingKind.Number ? ValueText : entry.Value as string ?? "";

    public string DefaultText => TextOf(entry.DefaultValue);

    /// <summary>Whether a step that way leads anywhere, for the arrows.</summary>
    public bool CanMove(int direction)
    {
        switch (Kind)
        {
            case SettingKind.Toggle:
                return entry.Value is true != direction > 0;
            case SettingKind.Number:
                double value = ToDouble(entry.Value);
                return direction > 0 ? value < limits.Max : value > limits.Min;
            case SettingKind.Choice:
                int index = ChoiceIndex(entry.Value);
                return index < 0 || (direction > 0 ? index < Choices.Count - 1 : index > 0);
            default:
                return false;
        }
    }

    /// <summary>One step up or down; a toggle and a list stop at their ends. True when the value changed.</summary>
    public bool Move(int direction)
    {
        switch (Kind)
        {
            case SettingKind.Toggle:
                return Set(direction > 0);
            case SettingKind.Number:
                return SetNumber(NumberSteps.Move(ToDouble(entry.Value), direction, Step, limits));
            case SettingKind.Choice:
                int current = ChoiceIndex(entry.Value);
                // A value outside the list, written by hand in the file, goes to an end of it.
                int next = current < 0 ? (direction > 0 ? 0 : Choices.Count - 1) : Math.Clamp(current + direction, 0, Choices.Count - 1);
                return Set(Choices[next].Value);
            default:
                return false;
        }
    }

    /// <summary>A toggle turned over, or a list's next value, the first after the last. True when the value changed.</summary>
    public bool Press() => Kind switch
    {
        SettingKind.Toggle => Set(entry.Value is not true),
        SettingKind.Choice when Choices.Count > 0 => Set(Choices[(ChoiceIndex(entry.Value) + 1) % Choices.Count].Value),
        _ => false,
    };

    /// <summary>Sets a number, kept in the bounds and in the entry's own type.</summary>
    public bool SetNumber(double value)
    {
        double kept = NumberSteps.Clamp(value, limits);
        if (IsWhole(entry.ValueType))
        {
            kept = Math.Round(kept);
        }

        try
        {
            return Set(Convert.ChangeType(kept, entry.ValueType, CultureInfo.InvariantCulture));
        }
        catch (OverflowException)
        {
            // Below 0 in an unsigned type, or past an integer's end: the step leads nowhere.
            return false;
        }
    }

    /// <summary>Sets a key, without its modifiers where the mod knows none; null clears it: ask only where <see cref="CanBeEmpty"/>.</summary>
    public bool SetKeys(KeyCombination? keys)
    {
        if (keys is null)
        {
            return Set(entry.ValueType.IsEnum ? Enum.Parse(entry.ValueType, "None") : "");
        }

        return entry.ValueType.IsEnum
            ? Enum.TryParse(entry.ValueType, keys.Key, out object? key) && Set(key)
            : Set(TakesModifiers ? keys.ToString() : keys.Key);
    }

    public bool SetText(string text) => Set(text);

    /// <summary>Back to the mod's default. True when the value changed, as for every change here.</summary>
    public bool ResetToDefault() => Kind != SettingKind.ReadOnly && Set(entry.DefaultValue);

    public bool RestoreBefore() => Set(Before);

    private bool Set(object? value)
    {
        object? old = entry.Value;
        if (Equals(old, value))
        {
            return false;
        }

        entry.Value = value;
        // The mod's own validator can refuse or correct the value.
        return !Equals(old, entry.Value);
    }

    private string TextOf(object? value)
    {
        switch (Kind)
        {
            case SettingKind.Toggle:
                return value is true ? texts.On : texts.Off;
            case SettingKind.Number:
                return NumberSteps.Format(ToDouble(value), texts.French);
            case SettingKind.Choice when ChoiceIndex(value) is >= 0 and int index:
                return Choices[index].Label;
            case SettingKind.Key when KeyCombination.Parse(value?.ToString()) is { } keys:
                return texts.Controls.Of(keys, texts.French);
            case SettingKind.PadButton when value is string { Length: > 0 } button:
                return texts.Controls.OfButton(button);
            case SettingKind.Key or SettingKind.PadButton when string.IsNullOrWhiteSpace(value?.ToString()) || value.ToString() == "None":
                return texts.None;
            default:
                return Convert.ToString(value, CultureInfo.InvariantCulture) is { Length: > 0 } text ? text : "-";
        }
    }

    private int ChoiceIndex(object? value)
    {
        for (int index = 0; index < Choices.Count; index++)
        {
            if (Equals(Choices[index].Value, value)
                || (value is string text && string.Equals(text, Choices[index].Value as string, StringComparison.OrdinalIgnoreCase)))
            {
                return index;
            }
        }

        return -1;
    }

    private static SettingKind KindOf(IEntry entry, SettingFacts facts, IReadOnlyList<Choice> choices)
    {
        Type type = entry.ValueType;
        if (type == typeof(bool))
        {
            return SettingKind.Toggle;
        }

        if (type.IsEnum && type.Name == "Key")
        {
            return SettingKind.Key;
        }

        if (type == typeof(string))
        {
            switch (facts.Kind)
            {
                case "key" or "keys":
                    return SettingKind.Key;
                case "button":
                    return SettingKind.PadButton;
            }
        }

        if (choices.Count > 0)
        {
            return SettingKind.Choice;
        }

        if (IsNumber(type))
        {
            return SettingKind.Number;
        }

        if (type != typeof(string))
        {
            return SettingKind.ReadOnly;
        }

        // A mod nothing describes: named as a key, and its default names one.
        return entry.Key.Contains("Key", StringComparison.OrdinalIgnoreCase) && KeyCombination.Parse(entry.DefaultValue as string) is not null
            ? SettingKind.Key
            : SettingKind.Text;
    }

    private static List<Choice> ChoicesOf(IEntry entry, SettingFacts facts, bool french)
    {
        if (entry.AcceptedValues is { Count: > 0 } accepted)
        {
            return [.. accepted.Select((value, index) => new Choice(value, Label(index, Convert.ToString(value, CultureInfo.InvariantCulture) ?? "")))];
        }

        if (facts.Choices is { Count: > 0 } named && (entry.ValueType == typeof(string) || IsNumber(entry.ValueType)))
        {
            return
            [
                .. named.Select((text, index) => new Choice(
                    Convert.ChangeType(text, entry.ValueType, CultureInfo.InvariantCulture), Label(index, text))),
            ];
        }

        // A flags enumeration holds sums its names do not list.
        if (entry.ValueType.IsEnum && !entry.ValueType.IsDefined(typeof(FlagsAttribute), false))
        {
            return [.. Enum.GetValues(entry.ValueType).Cast<object>().Distinct().Select((value, index) => new Choice(value, Label(index, Humanize(value.ToString()!))))];
        }

        return [];

        string Label(int index, string text) =>
            french && facts.ChoicesFr is { } translated && index < translated.Count ? translated[index] : text;
    }

    private static bool HoldsModifier(object? value) => KeyCombination.Parse(value as string)?.HasModifier == true;

    // MelonLoader gives the identifier as the display name when the mod gives none.
    private static string? GivenName(IEntry entry) =>
        string.IsNullOrWhiteSpace(entry.DisplayName) || entry.DisplayName == entry.Key ? null : entry.DisplayName;

    /// <summary>"SunShadowResolution" as "Sun shadow resolution"; a name with spaces stays as it is.</summary>
    internal static string Humanize(string name)
    {
        if (name.Contains(' ', StringComparison.Ordinal))
        {
            return name;
        }

        string[] words = WordStart.Split(name.Replace('_', ' ')).SelectMany(word => word.Split(' ')).Where(word => word.Length > 0).ToArray();
        return string.Join(' ', words.Select((word, index) =>
            index == 0 || (word.Length > 1 && word.All(letter => char.IsUpper(letter) || char.IsDigit(letter))) ? word : word.ToLowerInvariant()));
    }

    internal static bool IsWhole(Type type) =>
        Type.GetTypeCode(type) is >= TypeCode.SByte and <= TypeCode.UInt64;

    internal static bool IsNumber(Type type) => !type.IsEnum && Type.GetTypeCode(type) is >= TypeCode.SByte and <= TypeCode.Decimal;

    private static double ToDouble(object? value) => Convert.ToDouble(value, CultureInfo.InvariantCulture);
}
