namespace OTH.ModSettings.Core;

/// <summary>A line being typed. The caret stays at the end.</summary>
internal class TypedLine(string start)
{
    public const int MaxLength = 200;

    public string Text { get; private set; } = start;

    /// <summary>Adds a character; true when it was taken.</summary>
    public bool Add(char character)
    {
        if (char.IsControl(character) || !Takes(character))
        {
            return false;
        }

        string kept = KeptBefore(character);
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

    /// <summary>The end of the text that fits, with the caret.</summary>
    public string Shown(int characters) => (Text.Length <= characters ? Text : "…" + Text[^(characters - 1)..]) + "|";

    protected virtual bool Takes(char character) => true;

    /// <summary>What of the text stays before the character added.</summary>
    protected virtual string KeptBefore(char character) => Text;

    protected virtual void Edit(string text) => Text = text;
}
