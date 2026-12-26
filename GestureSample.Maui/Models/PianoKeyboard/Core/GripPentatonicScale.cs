namespace GestureSample.Maui.Models;

/// <summary>Bottom-to-top pentatonic rows, repeated within each hand's octave.</summary>
public static class GripPentatonicScale
{
    private static readonly string[] Notes = { "c", "d", "e", "g", "a" };

    public static string? AssetForKey(int keyIndex, int rows, int columns)
    {
        if (columns != 2 || rows <= 0 || keyIndex < 0 || keyIndex / columns >= rows)
            return null;

        int row = keyIndex / columns;
        // Grip keys are stored bottom first, with left then right in each row.
        int octave = keyIndex % columns == 0 ? 3 : 5;
        return $"Grip/{Notes[row % Notes.Length]}{octave}.wav";
    }
}
