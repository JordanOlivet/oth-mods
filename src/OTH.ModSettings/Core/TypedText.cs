namespace OTH.ModSettings.Core;

/// <summary>
/// The value being typed for a setting. The first character typed replaces a number, and follows a text.
/// </summary>
internal sealed class TypedText(Setting setting) : TypedLine(setting.EditText)
{
    private readonly string start = setting.EditText;
    private bool untouched = true;

    public Setting Setting { get; } = setting;

    /// <summary>The last try to keep it failed: it is no number.</summary>
    public bool Refused { get; private set; }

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

    protected override bool Takes(char character) =>
        Setting.Kind != SettingKind.Number || character is (>= '0' and <= '9') or '-' or '.' or ',';

    protected override string KeptBefore(char character) => untouched && Setting.Kind == SettingKind.Number ? "" : Text;

    protected override void Edit(string text)
    {
        base.Edit(text);
        untouched = false;
        Refused = false;
    }
}
