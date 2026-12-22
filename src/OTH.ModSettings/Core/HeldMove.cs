namespace OTH.ModSettings.Core;

/// <summary>
/// Turns a direction held on the stick, the d-pad or the arrows into moves: one at once, then repeated after a short
/// wait, faster once held for long.
/// </summary>
internal sealed class HeldMove
{
    public const double FirstRepeatSeconds = 0.4;
    public const double RepeatSeconds = 0.09;
    public const double FastRepeatSeconds = 0.035;
    public const double FastAfterSeconds = 1.6;

    private const double PressAt = 0.5;
    // Below the press, so a stick resting near the limit does not press again and again.
    private const double ReleaseAt = 0.35;

    private PanelAction? held;
    private double heldSince;
    private double nextRepeat;

    /// <summary>The move of this frame, null when there is none. Up is positive in <paramref name="y"/>.</summary>
    public PanelAction? Update(double x, double y, double nowSeconds)
    {
        PanelAction? direction = Direction(x, y, held is null ? PressAt : ReleaseAt);
        if (direction != held)
        {
            // From one direction to another the new one must be a full press.
            held = Direction(x, y, PressAt);
            heldSince = nowSeconds;
            nextRepeat = nowSeconds + FirstRepeatSeconds;
            return held;
        }

        if (held is null || nowSeconds < nextRepeat)
        {
            return null;
        }

        nextRepeat = nowSeconds + (nowSeconds - heldSince >= FastAfterSeconds ? FastRepeatSeconds : RepeatSeconds);
        return held;
    }

    private static PanelAction? Direction(double x, double y, double limit)
    {
        if (System.Math.Abs(x) < limit && System.Math.Abs(y) < limit)
        {
            return null;
        }

        return System.Math.Abs(x) > System.Math.Abs(y)
            ? (x > 0 ? PanelAction.Right : PanelAction.Left)
            : (y > 0 ? PanelAction.Up : PanelAction.Down);
    }
}
