namespace GestureSample.Maui.Models;

internal static class GripDistanceLimit
{
    public static int Resolve(int rows, int configured, bool enabled, int distance) =>
        Math.Clamp(Math.Min(configured, enabled ? distance : int.MaxValue), 1, Math.Max(1, rows - 1));

    public static bool Fits(bool[]? bits, int columns, int maximum)
    {
        if (bits == null) return true;
        columns = Math.Max(1, columns);
        for (int column = 0; column < columns; column++)
        {
            int first = -1;
            for (int index = column; index < bits.Length; index += columns)
            {
                if (!bits[index]) continue;
                if (first < 0) first = index;
                if ((index - first) / columns > maximum) return false;
            }
        }
        return true;
    }

    public static bool DoesNotShrink(bool[] first, bool[] second, int columns)
    {
        if (first.Length != second.Length || columns < 1) return false;
        for (int column = 0; column < columns; column++)
        {
            int Span(bool[] bits)
            {
                int lower = -1, upper = -1;
                for (int index = column; index < bits.Length; index += columns)
                    if (bits[index]) { if (lower < 0) lower = index; upper = index; }
                return upper - lower;
            }
            if (Span(second) < Span(first)) return false;
        }
        return true;
    }
}
