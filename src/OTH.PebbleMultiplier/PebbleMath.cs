namespace OTH.PebbleMultiplier;

/// <summary>The multiplication rule, free of BepInEx and of the game, so it is tested alone.</summary>
internal static class PebbleMath
{
    /// <summary>The multiplier to apply for a configured value: below 1, gains stay unchanged.</summary>
    public static int EffectiveMultiplier(int configured) => configured < 1 ? 1 : configured;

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
