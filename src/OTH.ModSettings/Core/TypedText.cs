namespace OTH.ModSettings.Core;

/// <summary>
/// The value being typed for a setting. The first character typed replaces a number, and follows a text; the caret stays
/// at the end.
/// </summary>
internal sealed class TypedText(Setting setting)
{
    public const int MaxLength = 200;

    private readonly string start = setting.EditText;
    private bool untouched = true;

    public Setting Setting { get; } = setting;

    public string Text { get; private set; } = setting.EditText;

    /// <summary>The last try to keep it failed: it is no number.</summary>
    public bool Refused { get; private set; }

    /// <summary>Adds a character; true when it was taken.</summary>
    public bool Add(char character)
    {
        bool number = Setting.Kind == SettingKind.Number;
        if (char.IsControl(character) || (number && character is not ((>= '0' and <= '9') or '-' or '.' or ',')))
        {
            return false;
        }

        string kept = untouched && number ? "" : Text;
        if (kept.Length >= MaxLength)
        {
            return false;
        }

        Edit(kept + character);
        return true;
    }

    /// <summary>Takes the last character off; true when there was one.</summary>
    public bool Erase()
    {
        if (Text.Length == 0)
        {
            return false;
        }

        Edit(Text[..^1]);
        return true;
    }

    /// <summary>Gives the text to the setting. False when it is refused, and stays to be corrected.</summary>
    public bool Keep(out bool changed)
    {
        changed = false;
        // A number shows four decimals: kept as it was, it must not lose the others.
        if (Text == start)
        {
            return true;
        }

        if (Setting.Kind != SettingKind.Number)
        {
            changed = Setting.SetText(Text);
            return true;
        }

        if (NumberSteps.Parse(Text) is not { } number)
        {
            Refused = true;
            return false;
        }

        changed = Setting.SetNumber(number);
        return true;
    }

    /// <summary>The end of the text that fits, with the caret.</summary>
    public string Shown(int characters) => (Text.Length <= characters ? Text : "…" + Text[^(characters - 1)..]) + "|";

    private void Edit(string text)
    {
        Text = text;
        untouched = false;
        Refused = false;
    }
}
