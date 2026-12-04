namespace OTH.PebbleMultiplier;

/// <summary>The multiplication rule, free of BepInEx and of the game, so it is tested alone.</summary>
internal static class PebbleMath
{
    /// <summary>The multiplier to apply for a configured value: below 1, gains stay unchanged.</summary>
    public static int EffectiveMultiplier(int configured) => configured < 1 ? 1 : configured;

    private const int MenuMaximum = 10;

    /// <summary>The values OTH Mod Manager's menu offers; a larger one stays settable in the file.</summary>
    public static readonly string[] MenuLabels = Labels();

    /// <summary>The menu position of a multiplier, or -1 when the menu does not offer it (shown "Custom").</summary>
    public static int MenuPosition(int multiplier) => multiplier >= 1 && multiplier <= MenuMaximum ? multiplier - 1 : -1;

    /// <summary>Whether a position names one of the menu's values; -1 ("Custom") does not.</summary>
    public static bool IsMenuPosition(int position) => position >= 0 && position < MenuMaximum;

    /// <summary>The multiplier at a menu position.</summary>
    public static int MultiplierAt(int position) => position + 1;

    private static string[] Labels()
    {
        var labels = new string[MenuMaximum];
        for (int position = 0; position < MenuMaximum; position++)
        {
            labels[position] = "x" + MultiplierAt(position);
        }
        return labels;
    }

    /// <summary>
    /// The count the game's AddItem should add. Only pebbles gained in play are multiplied: a call
    /// that writes into a given profile builds a save (new game, migration) and keeps its count.
    /// </summary>
    public static int CountToAdd(uint itemId, uint moneyItemId, bool buildingProfile, int count, int multiplier)
    {
        return itemId == moneyItemId && !buildingProfile ? Multiply(count, multiplier) : count;
    }

    /// <summary>
    /// A gain is multiplied; zero and negative counts pass unchanged, since the game removes items
    /// through other methods and a negative count reaching the add path is not a gain.
    /// The product saturates at <see cref="int.MaxValue"/>: the game stores the balance in an int.
    /// </summary>
    public static int Multiply(int count, int multiplier)
    {
        if (count <= 0)
        {
            return count;
        }
        long product = (long)count * multiplier;
        return product > int.MaxValue ? int.MaxValue : (int)product;
    }
}
