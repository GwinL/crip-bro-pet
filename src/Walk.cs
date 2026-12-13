using System;

internal sealed class Walk
{
    public double X;
    public int Direction = 1;
    public double Phase { get; private set; }

    // Advance the stride by distance so feet keep pace at any frame rate.
    public void Advance(double seconds, double left, double right)
    {
        X = Math.Max(left, Math.Min(X, right));
        if (right <= left) return;
        double next = X + Direction * 68 * Math.Min(seconds, 0.1);
        double previous = X;
        X = Math.Max(left, Math.Min(next, right));
        if (X >= right) Direction = -1;
        if (X <= left) Direction = 1;
        Phase = (Phase + Math.Abs(X - previous) / 48) % 1;
    }
}
