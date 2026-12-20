namespace OTH.GarageStatistics.Core;

internal enum PadGesture
{
    None,
    Tap,
    Hold,
}

/// <summary>
/// Tells a tap from a hold on one pad button (spec 4.11): a press shorter than the hold time is a tap, fired on its
/// release; a press that reaches it is a hold, fired once at that moment, and its release does nothing.
/// </summary>
internal sealed class TapHold
{
    private bool down;
    private bool held;
    private bool blocked;
    private double downAt;

    /// <summary>Ignores the button until it is released: a button held while the card appears does nothing.</summary>
    public void Block() => blocked = true;

    /// <summary>The gesture the button's state at <paramref name="nowSeconds"/> completes, if any.</summary>
    public PadGesture Update(bool pressed, double nowSeconds, double holdSeconds)
    {
        if (blocked)
        {
            blocked = pressed;
            down = false;
            return PadGesture.None;
        }

        if (pressed)
        {
            if (!down)
            {
                down = true;
                held = false;
                downAt = nowSeconds;
                return PadGesture.None;
            }

            if (!held && nowSeconds - downAt >= holdSeconds)
            {
                held = true;
                return PadGesture.Hold;
            }

            return PadGesture.None;
        }

        if (!down)
        {
            return PadGesture.None;
        }

        down = false;
        if (held)
        {
            return PadGesture.None;
        }

        // A release seen after the hold time, the hold not fired (a frame that came late), counts as a hold.
        return nowSeconds - downAt >= holdSeconds ? PadGesture.Hold : PadGesture.Tap;
    }
}
