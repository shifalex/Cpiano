namespace GestureSample.Maui.Models;

public enum GripInstrument { Rhodes = 0, Acoustic = 1 }

/// <summary>Bottom-to-top pentatonic rows, ascending one octave every five rows.</summary>
public static class GripPentatonicScale
{
    private static readonly string[] Notes = { "c", "d", "e", "g", "a" };

    public static string? AssetForKey(int keyIndex, int rows, int columns, GripInstrument instrument = GripInstrument.Rhodes)
    {
        if (columns != 2 || rows <= 0 || keyIndex < 0 || keyIndex / columns >= rows)
            return null;

        int row = keyIndex / columns;
        // Grip keys are stored bottom first, with left then right in each row.
        int octave = (keyIndex % columns == 0 ? 3 : 5) + row / Notes.Length;
        return $"Grip/{instrument}/{Notes[row % Notes.Length]}{octave}.wav";
    }
}
