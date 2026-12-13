using System;

internal class Walk
{
    public double X;
    public int Direction = 1;
    public double Phase { get; private set; }
    public double Turn { get; private set; }

    // Step length controls the animation independently of the display frame rate.
    public void Advance(double seconds, double left, double right)
    {
        X = Math.Max(left, Math.Min(X, right));
        if (right <= left) return;
        if (Turn > 0) {
            Turn = Math.Max(0,Turn-seconds);
            return;
        }
        double previous = X;
        double distance = Direction > 0 ? right-X : X-left;
        double speed = 78 * Math.Min(1,.38 + distance/42);
        X = Math.Max(left,Math.Min(right,X+Direction*speed*seconds));
        if (X >= right || X <= left) {
            Direction = X >= right ? -1 : 1;
            Turn = .18;
        }
        Phase = (Phase + Math.Abs(X - previous) / 72) % 1;
    }
}
