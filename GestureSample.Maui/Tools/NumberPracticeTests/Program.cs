using GestureSample.Maui.Models;

int checks = 0;
void Check(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
    checks++;
}

var quantity = new NumberPracticeOptions();
Check(quantity.Choices().Select(choice => choice.Total).SequenceEqual(Enumerable.Range(1, 10)),
    "Quantity targets have equal representation, from one through ten");
Check(quantity.AllowsParts(2, 3) && quantity.AllowsParts(4, 1), "Quantity accepts different arrangements with the same total");
Check(!quantity.AllowsParts(-1, 6), "An invalid three-group keyboard state cannot pass");

var partitions = new NumberPracticeOptions { IsPartition = true, Minimum = 5, Maximum = 5 };
Check(partitions.Choices().Select(choice => (choice.First, choice.Second)).ToHashSet()
    .SetEquals(new[] { (5, 0), (4, 1), (3, 2) }), "Swapped partitions count once");
partitions.CountSwappedOnce = false;
Check(partitions.Choices().Count() == 6, "Swapped partitions can be separate answers");
partitions.AllowZeroPart = false;
Check(partitions.Choices().Count() == 4 && !partitions.AllowsParts(0, 5), "Zero is excluded from generation and validation");
partitions.Minimum = partitions.Maximum = 1;
Check(!partitions.Choices().Any(), "Settings with no possible partition are detected");
partitions.Minimum = 7;
partitions.Maximum = 3;
Check(!partitions.Choices().Any(), "A reversed range has no exercises");

foreach (bool partition in new[] { false, true })
foreach (bool zero in new[] { false, true })
foreach (bool swapped in new[] { false, true })
foreach (NumberSelection selection in Enum.GetValues<NumberSelection>())
foreach (int minimum in Enumerable.Range(1, 10))
foreach (int maximum in Enumerable.Range(minimum, 11 - minimum))
{
    var options = new NumberPracticeOptions
    {
        IsPartition = partition, AllowZeroPart = zero, CountSwappedOnce = swapped,
        Selection = selection, Minimum = minimum, Maximum = maximum
    };
    var choices = options.Choices().ToArray();
    int expected = 0;
    for (int total = minimum; total <= maximum; total++)
    {
        if (selection == NumberSelection.Even && total % 2 != 0 || selection == NumberSelection.Odd && total % 2 == 0) continue;
        if (!partition) expected++;
        else for (int left = 0; left <= 5; left++)
        {
            int right = total - left;
            if (right < 0 || right > 5 || (!zero && (left == 0 || right == 0))) continue;
            if (!swapped || left >= right) expected++;
        }
    }
    Check(choices.Length == expected, "Every range, parity and commutativity combination has the expected answer count");
    Check(choices.Distinct().Count() == choices.Length, "Choices contain no duplicates");
    Check(choices.All(choice => choice.First + choice.Second == choice.Total &&
        choice.Total <= options.KeyCount && (!partition || (choice.First <= 5 && choice.Second <= 5))),
        "Every allowed answer fits the two fixed sides of five keys");
}

Check(!new NumberPracticeOptions { IsPartition = true }.AllowsParts(6, 1), "A partition part cannot exceed five");
Check(NumberPracticeOptions.CountPartition(new[] { true, false, true, false, true, false, true, false, false, true }) == (3, 2),
    "Scattered presses count by side, not contiguous runs");
Check(NumberPracticeOptions.CountPartition(Enumerable.Repeat(true, 10).ToArray()) == (5, 5), "Full keyboard is five plus five");
Check(NumberPracticeOptions.CountPartition(new[] { false, false, false, false, false, true, true, false, false, false }) == (0, 2),
    "An empty left side remains zero");
var progress = new NumberBlindProgress(NumberFeedbackMode.Automatic);
Check(!progress.IsBlind, "New practice starts with visible feedback");
progress.RecordAttempt(true);
progress.RecordAttempt(false);
progress.RecordAttempt(true);
Check(!progress.IsBlind && progress.VisibleSuccesses == 2, "Mistakes do not erase successful visible attempts");
progress.RecordAttempt(true);
Check(progress.IsBlind, "The third visible success starts blind mode");
progress.RecordAttempt(false);
Check(progress.IsBlind, "A mistake cannot reveal the count after blind mode starts");
Check(new NumberBlindProgress(NumberFeedbackMode.Automatic, progress.VisibleSuccesses).IsBlind,
    "Saved progress keeps blind mode on when reopening practice");
var visible = new NumberBlindProgress(NumberFeedbackMode.Visible, 3);
for (int i = 0; i < 8; i++) visible.RecordAttempt(true);
Check(!visible.IsBlind, "An explicit visible setting stays visible");
Check(new NumberBlindProgress(NumberFeedbackMode.Blind).IsBlind, "Immediate blind mode is supported");
Check(!new NumberBlindProgress(NumberFeedbackMode.Automatic).IsBlind, "An explicit reset starts visibly again");

Console.WriteLine($"Passed {checks} Number practice checks.");
