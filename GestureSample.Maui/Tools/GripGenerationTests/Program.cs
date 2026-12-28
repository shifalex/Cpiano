using GestureSample.Maui;
using GestureSample.Maui.Handlers;
using GestureSample.Maui.Models;

internal partial class Generator
{
    // Platform and owner boundaries only; all settings and generation rules are production code.
    private sealed class GameConfig { public KeyboardConfig KeyboardConfig { get; } = new(); }
    private enum Direction { Left, Right }
    private readonly GameConfig Config = new();
    private bool[] BitArrayQuestion = Array.Empty<bool>();
    private int _questionNumber;
    private Direction? whichHand;

    private static void Main()
    {
        int checks = 0;
        void Check(bool condition, string message)
        {
            checks++;
            if (!condition) throw new Exception(message);
        }
        Check(!GripChildPreferences.LimitGripDistance && GripChildPreferences.MaximumGripDistance == 4,
            "Maximum distance defaults to 4 and is off");
        Check(!new KeyboardConfig().AllowEasyGripDownsizing, "Downsizing defaults to off");
        Check(TwoHandCombinationOptions.Easy.HasFlag(TwoHandCombinationOptions.RaiseBothEqually),
            "Easy enables raising both upper fingers equally by default");
        var random = new Random(20261128);
        foreach (int rows in new[] { 5, 7, 8, 12 })
        foreach (bool twoHands in new[] { false, true })
        foreach (bool bottom in new[] { false, true })
        foreach (int maximum in new[] { 1, 2, 4, 11 })
        {
            var generator = new Generator();
            var keyboard = generator.Config.KeyboardConfig;
            keyboard.Rows = rows;
            keyboard.KeysInRow = 2;
            keyboard.IsVerticalPrecisionPinchExercise = true;
            keyboard.PrecisionShiftAxis = PrecisionShiftAxis.Vertical;
            keyboard.PrecisionShiftBothHands = twoHands;
            keyboard.IsTwoHandCopyMemorize = twoHands;
            keyboard.PrecisionPinchMaxInterval = twoHands ? 5 : int.MaxValue;
            generator.BitArrayQuestion = new bool[rows * 2];
            GripChildPreferences.LimitGripDistance = true;
            GripChildPreferences.MaximumGripDistance = maximum;
            GripChildPreferences.StartAtBottom = bottom;
            for (int sample = 0; sample < 100; sample++)
            {
                var bits = generator.GenerateTwoKeyPinch(random, 0, rows * 2);
                Check(bits.Count(bit => bit) == (twoHands ? 4 : 2), "Two distinct fingers for each active hand");
                Check(GripDistanceLimit.Fits(bits, 2, Math.Min(maximum, keyboard.PrecisionPinchMaxInterval)),
                    "Every generated grip respects the maximum distance");
                if (twoHands && generator.TryTransformOneHandForCopyMemorize(random, bits, out var next))
                    Check(GripDistanceLimit.Fits(next, 2, maximum), "Continued two-hand practice respects the limit");
                generator.BitArrayQuestion = bits;
                if (!twoHands)
                {
                    generator.TransformPrecisionCopyQuestion(random);
                    Check(GripDistanceLimit.Fits(generator.BitArrayQuestion, 2, maximum), "Continued single-hand practice respects the limit");
                }
            }
            GripChildPreferences.LimitGripDistance = false;
            Check(generator.MaximumGripInterval == Math.Min(rows - 1, keyboard.PrecisionPinchMaxInterval),
                "Turning the limit off restores the stage's normal range");
            GripChildPreferences.LimitGripDistance = true;
            keyboard.IsPrecisionShiftExercise = true;
            Check(generator.MaximumGripInterval == Math.Min(rows - 1, keyboard.PrecisionPinchMaxInterval),
                "The preference does not limit other grip activities");
        }
        foreach (bool easy in new[] { false, true })
        foreach (bool downsizing in new[] { false, true })
        foreach (bool keepBottom in new[] { false, true })
        foreach (bool vary in new[] { false, true })
        foreach (int rows in new[] { 7, 8, 12 })
        {
            var generator = new Generator();
            var keyboard = generator.Config.KeyboardConfig;
            keyboard.Rows = rows;
            keyboard.KeysInRow = 2;
            keyboard.IsEasyTwoHandCombinationStage = easy;
            keyboard.AllowEasyGripDownsizing = downsizing;
            keyboard.KeepLeftHandAtBottom = keepBottom;
            keyboard.RandomizeTwoHandCombinationSizes = vary;
            keyboard.TwoHandCombinationOptions = easy ? TwoHandCombinationOptions.Easy : TwoHandCombinationOptions.Hard;
            bool sawShrink = false, sawBothUpper = false;
            for (int question = 0; question < 300; question++)
            {
                generator._questionNumber = question;
                var pair = generator.GenerateTwoHandCombinationPair(random);
                sawBothUpper |= generator._twoHandCombinationKind == TwoHandCombinationOptions.RaiseBothEqually;
                foreach (var bits in new[] { pair.First, pair.Second })
                    Check(Enumerable.Range(0, 2).All(column => Enumerable.Range(0, rows).Count(row => bits[2 * row + column]) == 2),
                        "Each transformation has two distinct fingers per hand");
                bool shrinks = !GripDistanceLimit.DoesNotShrink(pair.First, pair.Second, 2);
                sawShrink |= shrinks;
                Check(!easy || downsizing || !shrinks, "Unchecked Easy downsizing never shrinks either hand");
            }
            Check(easy && !downsizing || sawShrink, "Enabled downsizing and Hard practice retain shrinking questions");
            Check(!easy || sawBothUpper, "Default Easy practice includes the both-upper option in its question mix");
            // Exercise live opt-out with a queued half-derived shrinking question.
            keyboard.IsEasyTwoHandCombinationStage = true;
            keyboard.AllowEasyGripDownsizing = true;
            keyboard.TwoHandCombinationOptions = TwoHandCombinationOptions.LessThanHalf;
            generator._questionNumber = 10;
            generator._pendingHalfDerivedFirst = generator._pendingHalfDerivedSecond = null;
            generator.GenerateTwoHandCombinationPair(random);
            keyboard.AllowEasyGripDownsizing = false;
            var afterOptOut = generator.GenerateTwoHandCombinationPair(random);
            Check(GripDistanceLimit.DoesNotShrink(afterOptOut.First, afterOptOut.Second, 2),
                "Live opt-out discards a queued shrinking question");
        }
        foreach (var option in Enum.GetValues<TwoHandCombinationOptions>()
            .Where(option => (int)option > 0 && ((int)option & ((int)option - 1)) == 0 &&
                (option & TwoHandCombinationOptions.EasyExcluded) == 0 && option != TwoHandCombinationOptions.NearHalf))
        {
            var generator = new Generator();
            var keyboard = generator.Config.KeyboardConfig;
            keyboard.Rows = 12;
            keyboard.KeysInRow = 2;
            keyboard.IsEasyTwoHandCombinationStage = true;
            keyboard.KeepLeftHandAtBottom = true;
            keyboard.TwoHandCombinationOptions = option;
            generator._questionNumber = 10;
            for (int sample = 0; sample < 60; sample++)
            {
                var pair = generator.GenerateTwoHandCombinationPair(random);
                Check(GripDistanceLimit.DoesNotShrink(pair.First, pair.Second, 2),
                    "Each individually selected Easy family respects downsizing opt-out: " + option);
            }
        }
        foreach (int rows in new[] { 7, 8, 12 })
        foreach (bool vary in new[] { false, true })
        foreach (bool keepBottom in new[] { false, true })
        foreach (var anchor in Enum.GetValues<GripAnchorHand>())
        foreach (bool downsizing in new[] { false, true })
        {
            var generator = new Generator();
            var keyboard = generator.Config.KeyboardConfig;
            keyboard.Rows = rows;
            keyboard.KeysInRow = 2;
            keyboard.IsEasyTwoHandCombinationStage = true;
            keyboard.AllowEasyGripDownsizing = downsizing;
            keyboard.TwoHandCombinationOptions = TwoHandCombinationOptions.RaiseBothEqually;
            keyboard.RandomizeTwoHandCombinationSizes = vary;
            keyboard.KeepLeftHandAtBottom = keepBottom;
            keyboard.TwoHandCombinationAnchorHand = anchor;
            generator._questionNumber = 4; // After the existing four introductory comparisons.
            bool sawAddition = false, sawSubtraction = false;
            bool sawUp = false, sawDown = false;
            for (int sample = 0; sample < 100; sample++)
            {
                var pair = generator.GenerateTwoHandCombinationPair(random);
                int[][] from = Enumerable.Range(0, 2).Select(column => Enumerable.Range(0, rows)
                    .Where(row => pair.First[row * 2 + column]).ToArray()).ToArray();
                int[][] to = Enumerable.Range(0, 2).Select(column => Enumerable.Range(0, rows)
                    .Where(row => pair.Second[row * 2 + column]).ToArray()).ToArray();
                Check(generator._twoHandCombinationKind == TwoHandCombinationOptions.RaiseBothEqually,
                    "Selecting only the new Easy option generates that option");
                Check(from.All(hand => hand.Length == 2) && to.All(hand => hand.Length == 2),
                    "Both-upper changes keep two distinct fingers per hand");
                Check(from[0][0] == to[0][0] && from[1][0] == to[1][0],
                    "Both base fingers stay in place");
                int movement = to[0][1] - from[0][1];
                Check(movement != 0 && to[1][1] - from[1][1] == movement,
                    "Only the upper fingers move, by the same signed distance");
                Check(downsizing || movement > 0, "Downward movement respects Allow downsizing");
                Check(generator.GetBothUpperActionText() == (movement < 0 ? "LOWER BOTH EQUALLY" : "RAISE BOTH EQUALLY"),
                    "The instruction and narration match the generated direction");
                sawUp |= movement > 0;
                sawDown |= movement < 0;
                int[] before = from.Select(hand => hand[1] - hand[0] + 1).ToArray();
                int[] after = to.Select(hand => hand[1] - hand[0] + 1).ToArray();
                Check(before[0] - before[1] == after[0] - after[1], "The missing complement/difference is preserved");
                if (!vary)
                    Check(before.Order().SequenceEqual(movement > 0 ? new[] { 2, 5 } : new[] { 3, 6 }) &&
                        after.Order().SequenceEqual(movement > 0 ? new[] { 3, 6 } : new[] { 2, 5 }),
                        "Fixed Easy examples include the exact forward and reverse subtraction/addition pairs");
                sawAddition |= from[0][0] == from[1][0];
                sawSubtraction |= from[0][1] == from[1][1];
            }
            Check(sawAddition && sawSubtraction, "Easy offers both bottom-aligned addition and top-aligned subtraction");
            Check(sawUp && sawDown == downsizing,
                $"Both directions follow downsizing: rows={rows}, vary={vary}, keepBottom={keepBottom}, anchor={anchor}, downsizing={downsizing}");
        }
        Console.WriteLine($"Passed {checks} grip settings and generated-exercise checks.");
    }
}

namespace Microsoft.Maui.Storage
{
    internal sealed class Preferences
    {
        public static Preferences Default { get; } = new();
        private readonly Dictionary<string, object> values = new();
        public T Get<T>(string key, T fallback) => values.TryGetValue(key, out var value) ? (T)value : fallback;
        public void Set<T>(string key, T value) where T : notnull => values[key] = value;
    }
}
