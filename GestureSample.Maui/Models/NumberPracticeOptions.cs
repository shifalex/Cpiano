namespace GestureSample.Maui.Models;

public enum NumberSelection { All, Even, Odd }
public enum NumberFeedbackMode { Automatic, Visible, Blind }

/// <summary>Rules shared by the Number settings page and exercise generation.</summary>
public sealed class NumberPracticeOptions
{
    public bool IsPartition { get; set; }
    public bool ParallelInput { get; set; } = true;
    public bool ContinueFromPrevious { get; set; } = true;
    public int Minimum { get; set; } = 1;
    public int Maximum { get; set; } = 10;
    public NumberSelection Selection { get; set; }
    public bool AllowZeroPart { get; set; } = true;
    public bool CountSwappedOnce { get; set; } = true;
    public NumberFeedbackMode Feedback { get; set; } = NumberFeedbackMode.Automatic;

    public int KeyCount => 10;

    public static (int First, int Second) CountPartition(bool[] keys)
    {
        if (keys.Length != 10) throw new ArgumentException("Partition requires two sides of five keys.", nameof(keys));
        return (keys.Take(5).Count(pressed => pressed), keys.Skip(5).Count(pressed => pressed));
    }

    public bool AllowsTotal(int total) => total >= Minimum && total <= Maximum && total is >= 1 and <= 10 &&
        (Selection switch
        {
            NumberSelection.All => true,
            NumberSelection.Even => total % 2 == 0,
            NumberSelection.Odd => total % 2 != 0,
            _ => false
        });

    public bool AllowsParts(int first, int second) => first >= 0 && second >= 0 &&
        AllowsTotal(first + second) && (!IsPartition ||
            (first <= 5 && second <= 5 && (AllowZeroPart || (first > 0 && second > 0))));

    public IEnumerable<(int First, int Second, int Total)> Choices()
    {
        for (int total = 1; total <= 10; total++)
        {
            if (!AllowsTotal(total)) continue;
            if (!IsPartition) { yield return (0, total, total); continue; }
            for (int first = 0; first <= total; first++)
            {
                int second = total - first;
                if (AllowsParts(first, second) && (!CountSwappedOnce || first >= second))
                    yield return (first, second, total);
            }
        }
    }
}

/// <summary>Visible successes accumulate; blind mode never reverses after a mistake.</summary>
public sealed class NumberBlindProgress
{
    public int VisibleSuccesses { get; private set; }
    public bool IsBlind => Mode == NumberFeedbackMode.Blind ||
        (Mode == NumberFeedbackMode.Automatic && VisibleSuccesses >= 3);
    public NumberFeedbackMode Mode { get; }

    public NumberBlindProgress(NumberFeedbackMode mode, int visibleSuccesses = 0)
    {
        Mode = mode;
        VisibleSuccesses = Math.Clamp(visibleSuccesses, 0, 3);
    }

    public void RecordAttempt(bool correct)
    {
        if (Mode == NumberFeedbackMode.Automatic && !IsBlind && correct)
            VisibleSuccesses++;
    }
}
